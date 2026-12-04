using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using MoviesApi.Models;
using MoviesApi.Swagger;
using MoviesApi.Repositories;
using MoviesApi.Services;

namespace MoviesApi.Security;

public static class SecuritySetup
{
    public static void AddProjectSecurity(this WebApplicationBuilder builder)
    {
        var services = builder.Services;
        services.AddSingleton(provider =>
        {
            var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>() ?? new();
            if (Encoding.UTF8.GetByteCount(jwt.Key) < 32 || string.IsNullOrWhiteSpace(jwt.Issuer) ||
                string.IsNullOrWhiteSpace(jwt.Audience) || jwt.LifetimeMinutes is < 1 or > 120)
            {
                throw new InvalidOperationException("Укажите Jwt:Key (минимум 32 байта), Jwt:Issuer, Jwt:Audience и срок 1–120 минут.");
            }
            return jwt;
        });

        services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddSingleton<IAuthorizationHandler, RentalOwnerHandler>();
        services.AddAuthorizationBuilder()
            .AddPolicy(AccessPolicies.AdminOnly, policy => policy.RequireRole(AccessPolicies.AdminRole))
            .AddPolicy(AccessPolicies.RentalOwner, policy =>
                policy.RequireAuthenticatedUser().AddRequirements(new RentalOwnerRequirement()));

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<JwtSettings>((options, jwt) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new()
                {
                    ValidateIssuerSigningKey = true,
                    RequireSignedTokens = true,
                    IssuerSigningKey = jwt.SigningKey(),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = "unique_name",
                    RoleClaimType = "role"
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var id = context.Principal?.UserId();
                        var users = context.HttpContext.RequestServices.GetRequiredService<IUserService>();
                        var user = id.HasValue ? await users.GetActiveAsync(id.Value) : null;
                        if (user is null || context.Principal?.FindFirst("role")?.Value != user.Role)
                            context.Fail("Учётная запись неактивна или роль изменилась.");
                    }
                };
            });

        var origin = builder.Configuration["Cors:FrontendOrigin"]
            ?? throw new InvalidOperationException("Укажите Cors:FrontendOrigin.");
        services.AddCors(options => options.AddDefaultPolicy(policy => policy.WithOrigins(origin)
            .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
            .WithHeaders("Content-Type", "Authorization")
            .WithExposedHeaders("X-Total-Count", "Retry-After", "api-supported-versions")));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(AccessPolicies.LoginLimit, context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));
            options.OnRejected = async (rejection, cancellation) =>
            {
                if (rejection.Lease.TryGetMetadata(MetadataName.RetryAfter, out var delay))
                    rejection.HttpContext.Response.Headers.RetryAfter = Math.Ceiling(delay.TotalSeconds).ToString();
                await rejection.HttpContext.Response.WriteAsJsonAsync(new
                {
                    status = 429,
                    detail = "Слишком много попыток входа. Повторите через минуту."
                }, cancellation);
            };
        });

        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("all", new OpenApiInfo
            {
                Title = "Movies API",
                Version = "1.0 / 2.0",
                Description = "Выберите api-version у операции. Для отдельной схемы ответа переключите документ на 1.0 или 2.0."
            });
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "Movies API", Version = "1.0" });
            options.SwaggerDoc("v2", new OpenApiInfo { Title = "Movies API", Version = "2.0" });
            options.DocInclusionPredicate(MovieVersionDocumentation.Include);
            options.ResolveConflictingActions(MovieVersionDocumentation.Resolve);
            options.OperationFilter<ApiVersionDropdownOperationFilter>();

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            });
            options.OperationFilter<BearerOperationFilter>();
        });
    }
}

using Asp.Versioning;
using Microsoft.EntityFrameworkCore;
using MoviesApi.Data;
using MoviesApi.Mapping;
using MoviesApi.Repositories;
using MoviesApi.Services;
using MoviesApi.Security;
using MoviesApi.DTOs;
using System.ComponentModel.DataAnnotations;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<MoviesApiContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("MoviesApiContext")));

builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IMovieService, MovieService>();
builder.Services.AddScoped<IRentalService, RentalService>();
builder.Services.AddAutoMapper(_ => { }, typeof(MappingProfile));
builder.Services.AddControllers();
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = false;
    options.ReportApiVersions = true;
    options.ApiVersionReader = new QueryStringApiVersionReader("api-version");
}).AddMvc().AddApiExplorer(options => options.GroupNameFormat = "'v'VVV");
builder.Services.AddEndpointsApiExplorer();
builder.AddProjectSecurity();

var app = builder.Build();

if (args.Contains("--seed-admin", StringComparer.Ordinal))
{
    var dto = new RegisterDTO(builder.Configuration["AdminSeed:Login"] ?? "",
        builder.Configuration["AdminSeed:Password"] ?? "");
    Validator.ValidateObject(dto, new ValidationContext(dto), validateAllProperties: true);

    await using var scope = app.Services.CreateAsyncScope();
    var users = scope.ServiceProvider.GetRequiredService<IUserService>();
    if (!await users.CreateAdminAsync(dto))
        throw new InvalidOperationException("Логин уже занят. Выберите новый логин для администратора.");

    Console.WriteLine("Администратор создан.");
    return;
}

_ = app.Services.GetRequiredService<JwtSettings>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.RoutePrefix = "swagger-pr12";
        const string combinedDocument = "Movies API — выбор версии";
        options.SwaggerEndpoint("/swagger/all/swagger.json", combinedDocument);
        options.ConfigObject.AdditionalItems["urls.primaryName"] = combinedDocument;
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Movies API 1.0");
        options.SwaggerEndpoint("/swagger/v2/swagger.json", "Movies API 2.0");
    });
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

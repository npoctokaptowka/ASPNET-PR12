using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using MoviesApi.DTOs;

namespace MoviesApi.Security;

public sealed class JwtSettings
{
    public string Issuer { get; init; } = "";
    public string Audience { get; init; } = "";
    public string Key { get; init; } = "";
    public int LifetimeMinutes { get; init; } = 30;

    public SymmetricSecurityKey SigningKey() => new(Encoding.UTF8.GetBytes(Key));
}

public interface ITokenService
{
    TokenDTO Issue(UserDTO user);
}

public sealed class TokenService(JwtSettings settings) : ITokenService
{
    public TokenDTO Issue(UserDTO user)
    {
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(settings.LifetimeMinutes);
        var token = new JwtSecurityToken(
            settings.Issuer, settings.Audience,
            [
                new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new(JwtRegisteredClaimNames.UniqueName, user.Login),
                new("role", user.Role),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            ],
            notBefore: now, expires: expires,
            signingCredentials: new(settings.SigningKey(), SecurityAlgorithms.HmacSha256));

        return new(new JwtSecurityTokenHandler().WriteToken(token), expires, user);
    }
}

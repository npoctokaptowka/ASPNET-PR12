using Microsoft.AspNetCore.Authorization;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MoviesApi.DTOs;
using MoviesApi.Security;
using MoviesApi.Services;

namespace MoviesApi.Controllers;

[ApiController]
[ApiVersionNeutral]
[Route("api/auth")]
public sealed class AuthController(IUserService users) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterDTO dto)
    {
        var token = await users.RegisterAsync(dto);
        return token is null ? Problem(statusCode: 409, detail: "Логин уже занят.") : StatusCode(201, token);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(AccessPolicies.LoginLimit)]
    [ProducesResponseType(429)]
    public async Task<IActionResult> Login(LoginDTO dto)
    {
        var token = await users.LoginAsync(dto);
        return token is null ? Problem(statusCode: 401, detail: "Неверный логин или пароль.") : Ok(token);
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me() =>
        User.UserId() is int id && await users.GetActiveAsync(id) is { } user ? Ok(user) : Unauthorized();

    [HttpGet("admin")]
    [Authorize(Policy = AccessPolicies.AdminOnly)]
    public IActionResult Admin() => Ok(new { message = "Доступ администратора подтверждён." });
}

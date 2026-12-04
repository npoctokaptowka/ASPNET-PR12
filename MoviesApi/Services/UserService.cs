using AutoMapper;
using Microsoft.AspNetCore.Identity;
using MoviesApi.DTOs;
using MoviesApi.Models;
using MoviesApi.Repositories;
using MoviesApi.Security;

namespace MoviesApi.Services;

public interface IUserService
{
    Task<TokenDTO?> RegisterAsync(RegisterDTO dto);
    Task<TokenDTO?> LoginAsync(LoginDTO dto);
    Task<UserDTO?> GetActiveAsync(int id);
    Task<bool> CreateAdminAsync(RegisterDTO dto);
}

public sealed class UserService(IUserRepository users, IPasswordHasher<AppUser> hasher,
    IMapper mapper, ITokenService tokens) : IUserService
{
    public async Task<TokenDTO?> RegisterAsync(RegisterDTO dto)
    {
        var user = await CreateAsync(dto, AccessPolicies.UserRole);
        return user is null ? null : tokens.Issue(mapper.Map<UserDTO>(user));
    }

    public async Task<bool> CreateAdminAsync(RegisterDTO dto) =>
        await CreateAsync(dto, AccessPolicies.AdminRole) is not null;

    public async Task<TokenDTO?> LoginAsync(LoginDTO dto)
    {
        var user = await users.FindByLoginAsync(dto.Login.Trim().ToUpperInvariant());
        if (user is null || !user.IsActive ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password) == PasswordVerificationResult.Failed)
        {
            return null;
        }

        return tokens.Issue(mapper.Map<UserDTO>(user));
    }

    public async Task<UserDTO?> GetActiveAsync(int id)
    {
        var user = await users.FindByIdAsync(id);
        return user is { IsActive: true } ? mapper.Map<UserDTO>(user) : null;
    }

    private async Task<AppUser?> CreateAsync(RegisterDTO dto, string role)
    {
        var user = new AppUser
        {
            Login = dto.Login,
            NormalizedLogin = dto.Login.ToUpperInvariant(),
            Role = role
        };
        user.PasswordHash = hasher.HashPassword(user, dto.Password);
        return await users.TryAddAsync(user) ? user : null;
    }
}

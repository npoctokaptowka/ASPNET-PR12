using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MoviesApi.Data;
using MoviesApi.Models;

namespace MoviesApi.Repositories;

public interface IUserRepository
{
    Task<AppUser?> FindByLoginAsync(string normalizedLogin);
    Task<AppUser?> FindByIdAsync(int id);
    Task<bool> TryAddAsync(AppUser user);
}

public sealed class UserRepository(MoviesApiContext context) : IUserRepository
{
    public Task<AppUser?> FindByLoginAsync(string login) =>
        context.Users.AsNoTracking().SingleOrDefaultAsync(user => user.NormalizedLogin == login);

    public Task<AppUser?> FindByIdAsync(int id) =>
        context.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == id);

    public async Task<bool> TryAddAsync(AppUser user)
    {
        context.Users.Add(user);
        try
        {
            await context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return false;
        }
    }
}

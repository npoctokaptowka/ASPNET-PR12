using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MoviesApi.Data;
using MoviesApi.Models;

namespace MoviesApi.Repositories;

public interface IRepository<T> where T : class
{
    Task<int> CountAsync();
    Task<List<T>> ListAsync(int offset, int limit);
    Task<T?> FindAsync(int id);
    void Add(T entity);
    void Remove(T entity);
    Task<bool> SaveAsync();
}

public class Repository<T>(MoviesApiContext context) : IRepository<T> where T : class
{
    private DbSet<T> Entities => context.Set<T>();

    private IQueryable<T> WithRelated => (object)Entities switch
    {
        DbSet<Movie> movies => (IQueryable<T>)(object)movies.Include(movie => movie.Rentals),
        DbSet<Rental> rentals => (IQueryable<T>)(object)rentals.Include(rental => rental.Movie),
        _ => Entities
    };

    public Task<int> CountAsync() => Entities.CountAsync();

    public Task<List<T>> ListAsync(int offset, int limit) => WithRelated.AsNoTracking()
        .OrderBy(entity => EF.Property<int>(entity, "Id")).Skip(offset).Take(limit).ToListAsync();

    public Task<T?> FindAsync(int id) =>
        WithRelated.SingleOrDefaultAsync(entity => EF.Property<int>(entity, "Id") == id);

    public void Add(T entity) => Entities.Add(entity);
    public void Remove(T entity) => Entities.Remove(entity);

    public async Task<bool> SaveAsync()
    {
        try
        {
            await context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException
            { Number: 547 or 2601 or 2627 })
        {
            return false;
        }
    }
}

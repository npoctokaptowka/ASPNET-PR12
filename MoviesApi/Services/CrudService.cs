using AutoMapper;
using MoviesApi.Repositories;

namespace MoviesApi.Services;

public enum Outcome { Success, Missing, Conflict, Invalid }

public record Result(Outcome Outcome, string? Message = null);
public record Created<T>(Result Result, T? Value = default);
public record Page<T>(IReadOnlyList<T> Items, int TotalCount);

public interface ICrudService<TRead, TCreate, TUpdate, TPatch>
{
    Task<Page<TRead>> ListAsync(int page, int pageSize);
    Task<TRead?> GetAsync(int id);
    Task<Result> UpdateAsync(int id, TUpdate dto);
    Task<Result> PatchAsync(int id, TPatch dto);
    Task<Result> DeleteAsync(int id);
}

public abstract class CrudService<TEntity, TRead, TCreate, TUpdate, TPatch>(
    IRepository<TEntity> repository, IMapper mapper) :
    ICrudService<TRead, TCreate, TUpdate, TPatch> where TEntity : class
{
    protected IRepository<TEntity> Repository { get; } = repository;
    protected IMapper Mapper { get; } = mapper;

    protected static readonly Result Success = new(Outcome.Success);
    protected static readonly Result Missing = new(Outcome.Missing, "Запись не найдена.");
    protected static readonly Result Conflict = new(Outcome.Conflict, "Запись изменилась или связана с другими данными. Обновите список и повторите запрос.");

    public async Task<Page<TRead>> ListAsync(int page, int pageSize)
    {
        var count = await Repository.CountAsync();
        var offset = (long)(page - 1) * pageSize;
        if (offset >= count) return new([], count);
        var items = await Repository.ListAsync((int)offset, pageSize);
        return new(Mapper.Map<List<TRead>>(items), count);
    }

    public async Task<TRead?> GetAsync(int id)
    {
        var entity = await Repository.FindAsync(id);
        return entity is null ? default : Mapper.Map<TRead>(entity);
    }

    public Task<Result> UpdateAsync(int id, TUpdate dto) => EditAsync(id, dto);
    public Task<Result> PatchAsync(int id, TPatch dto) => EditAsync(id, dto);

    private async Task<Result> EditAsync<TWrite>(int id, TWrite dto)
    {
        var entity = await Repository.FindAsync(id);
        if (entity is null) return Missing;
        Mapper.Map(dto, entity);
        return await SaveAsync();
    }

    public async Task<Result> DeleteAsync(int id)
    {
        var entity = await Repository.FindAsync(id);
        if (entity is null) return Missing;
        var check = CanDelete(entity);
        if (check.Outcome != Outcome.Success) return check;
        Repository.Remove(entity);
        return await SaveAsync();
    }

    protected virtual Result CanDelete(TEntity entity) => Success;

    protected async Task<Result> SaveAsync() => await Repository.SaveAsync() ? Success : Conflict;
}

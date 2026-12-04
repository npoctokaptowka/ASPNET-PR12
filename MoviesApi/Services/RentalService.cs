using AutoMapper;
using MoviesApi.DTOs;
using MoviesApi.Models;
using MoviesApi.Repositories;

namespace MoviesApi.Services;

public interface IRentalService : ICrudService<RentalDTO, CreateRentalDTO, UpdateRentalDTO, PatchRentalDTO>
{
    Task<Created<RentalDTO>> CreateForUserAsync(int ownerId, CreateRentalDTO dto);
    Task<Result> ReturnAsync(int id);
}

public class RentalService(IRepository<Rental> rentals, IRepository<Movie> movies, IMapper mapper) :
    CrudService<Rental, RentalDTO, CreateRentalDTO, UpdateRentalDTO, PatchRentalDTO>(rentals, mapper),
    IRentalService
{
    public async Task<Created<RentalDTO>> CreateForUserAsync(int ownerId, CreateRentalDTO dto)
    {
        var movie = await movies.FindAsync(dto.MovieId);
        if (movie is null) return new(new(Outcome.Missing, "Фильм не найден."));
        if (!movie.IsAvailable) return new(new(Outcome.Conflict, "Фильм уже забронирован."));

        var rental = Mapper.Map<Rental>(dto);
        rental.Movie = movie;
        rental.OwnerId = ownerId;
        rental.ReservedAt = DateTime.UtcNow;
        movie.IsAvailable = false;
        Repository.Add(rental);

        var result = await SaveAsync();
        return new(result, result.Outcome == Outcome.Success ? Mapper.Map<RentalDTO>(rental) : null);
    }

    public async Task<Result> ReturnAsync(int id)
    {
        var rental = await Repository.FindAsync(id);
        if (rental is null || rental.ReturnedAt is not null)
            return new(Outcome.Missing, "Активное бронирование не найдено.");

        rental.ReturnedAt = DateTime.UtcNow;
        rental.Movie.IsAvailable = true;
        return await SaveAsync();
    }

    protected override Result CanDelete(Rental rental) => rental.ReturnedAt.HasValue
        ? Success
        : new(Outcome.Conflict, "Сначала отмените активное бронирование.");
}

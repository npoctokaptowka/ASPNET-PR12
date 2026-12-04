using AutoMapper;
using MoviesApi.DTOs;
using MoviesApi.Models;
using MoviesApi.Repositories;

namespace MoviesApi.Services;

public interface IMovieService : ICrudService<MovieDTO, CreateMovieDTO, UpdateMovieDTO, PatchMovieDTO>
{
    Task<Created<MovieDTO>> CreateAsync(CreateMovieDTO dto);
}

public class MovieService(IRepository<Movie> movies, IMapper mapper) :
    CrudService<Movie, MovieDTO, CreateMovieDTO, UpdateMovieDTO, PatchMovieDTO>(movies, mapper),
    IMovieService
{
    public async Task<Created<MovieDTO>> CreateAsync(CreateMovieDTO dto)
    {
        var movie = Mapper.Map<Movie>(dto);
        movie.CreatedAt = DateTime.UtcNow;
        Repository.Add(movie);

        var result = await SaveAsync();
        return new(result, result.Outcome == Outcome.Success ? Mapper.Map<MovieDTO>(movie) : null);
    }

    protected override Result CanDelete(Movie movie) => movie.Rentals.Count == 0
        ? Success
        : new(Outcome.Conflict, "У фильма есть записи о бронировании.");
}

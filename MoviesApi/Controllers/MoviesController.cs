using System.ComponentModel.DataAnnotations;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using MoviesApi.Security;
using MoviesApi.DTOs;
using MoviesApi.Services;

namespace MoviesApi.Controllers;

[ApiController]
[ApiVersion("1.0")]
[ApiVersion("2.0")]
[Route("api/[controller]")]
public class MoviesController(IMovieService service) : ControllerBase
{
    [HttpGet]
    [MapToApiVersion("1.0")]
    [ProducesResponseType<IReadOnlyList<MovieDTO>>(200)]
    public async Task<IActionResult> GetAll(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, int.MaxValue)] int pageSize = 10)
    {
        var result = await service.ListAsync(page, pageSize);
        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        return Ok(result.Items);
    }

    [HttpGet]
    [MapToApiVersion("2.0")]
    [ProducesResponseType<MovieCatalogV2>(200)]
    public async Task<IActionResult> GetAllV2(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, int.MaxValue)] int pageSize = 10)
    {
        var result = await service.ListAsync(page, pageSize);
        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        var items = result.Items.Select(movie => new CatalogMovieV2(
            movie.Id,
            new(movie.Title, movie.Director, movie.Country, movie.Genre, movie.ReleaseYear),
            new(movie.Rating, movie.Duration, movie.CreatedAt),
            new(movie.IsAvailable, movie.Rentals))).ToList();

        return Ok(new MovieCatalogV2(items, new(page, pageSize, result.TotalCount)));
    }

    [HttpGet("{id:int}")]
    [MapToApiVersion("1.0")]
    [MapToApiVersion("2.0")]
    public async Task<IActionResult> GetById(int id) =>
        await service.GetAsync(id) is { } item ? Ok(item) : NotFound();

    [Authorize(Policy = AccessPolicies.AdminOnly)]
    [HttpPost]
    [MapToApiVersion("1.0")]
    [MapToApiVersion("2.0")]
    public async Task<IActionResult> Create(CreateMovieDTO dto)
    {
        var result = await service.CreateAsync(dto);
        return result.Value is { } item
            ? CreatedAtAction(nameof(GetById), new Microsoft.AspNetCore.Routing.RouteValueDictionary
            {
                ["id"] = item.Id,
                ["api-version"] = Request.Query["api-version"].ToString()
            }, item)
            : ToHttp(result.Result);
    }

    [Authorize(Policy = AccessPolicies.AdminOnly)]
    [HttpPut("{id:int}")]
    [MapToApiVersion("1.0")]
    [MapToApiVersion("2.0")]
    public async Task<IActionResult> Update(int id, UpdateMovieDTO dto) =>
        ToHttp(await service.UpdateAsync(id, dto));

    [Authorize(Policy = AccessPolicies.AdminOnly)]
    [HttpPatch("{id:int}")]
    [MapToApiVersion("1.0")]
    [MapToApiVersion("2.0")]
    public async Task<IActionResult> Patch(int id, PatchMovieDTO dto) =>
        ToHttp(await service.PatchAsync(id, dto));

    [Authorize(Policy = AccessPolicies.AdminOnly)]
    [HttpDelete("{id:int}")]
    [MapToApiVersion("1.0")]
    [MapToApiVersion("2.0")]
    public async Task<IActionResult> Delete(int id) => ToHttp(await service.DeleteAsync(id));

    private IActionResult ToHttp(Result result) => result.Outcome switch
    {
        Outcome.Success => NoContent(),
        Outcome.Missing => Problem(statusCode: 404, detail: result.Message),
        Outcome.Conflict => Problem(statusCode: 409, detail: result.Message),
        _ => Problem(statusCode: 400, detail: result.Message)
    };
}

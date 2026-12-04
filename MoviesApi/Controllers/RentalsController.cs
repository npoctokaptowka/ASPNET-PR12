using System.ComponentModel.DataAnnotations;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using MoviesApi.Security;
using MoviesApi.DTOs;
using MoviesApi.Services;

namespace MoviesApi.Controllers;

[ApiController]
[ApiVersionNeutral]
[Authorize]
[Route("api/[controller]")]
public class RentalsController(IRentalService service, IAuthorizationService authorization) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = AccessPolicies.AdminOnly)]
    public async Task<IActionResult> GetAll(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, int.MaxValue)] int pageSize = 10)
    {
        var result = await service.ListAsync(page, pageSize);
        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        return Ok(result.Items);
    }

    [HttpGet("{id:int}")]
    public Task<IActionResult> GetById(int id) =>
        WithAccessAsync(id, rental => Task.FromResult<IActionResult>(Ok(rental)));

    [HttpPost]
    public async Task<IActionResult> Create(CreateRentalDTO dto)
    {
        if (User.UserId() is not int ownerId) return Unauthorized();
        var result = await service.CreateForUserAsync(ownerId, dto);
        return result.Value is { } item
            ? CreatedAtAction(nameof(GetById), new { id = item.Id }, item)
            : ToHttp(result.Result);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateRentalDTO dto) =>
        await WithAccessAsync(id, async _ => ToHttp(await service.UpdateAsync(id, dto)));

    [HttpPatch("{id:int}")]
    public async Task<IActionResult> Patch(int id, PatchRentalDTO dto) =>
        await WithAccessAsync(id, async _ => ToHttp(await service.PatchAsync(id, dto)));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) => await WithAccessAsync(id, async _ => ToHttp(await service.DeleteAsync(id)));

    [HttpPost("{id:int}/return")]
    public async Task<IActionResult> Return(int id) => await WithAccessAsync(id, async _ => ToHttp(await service.ReturnAsync(id)));

    private async Task<IActionResult> WithAccessAsync(int id, Func<RentalDTO, Task<IActionResult>> action)
    {
        var rental = await service.GetAsync(id);
        if (rental is null) return NotFound();

        var access = await authorization.AuthorizeAsync(User, rental, AccessPolicies.RentalOwner);
        return access.Succeeded
            ? await action(rental)
            : Problem(statusCode: 403, detail: "Это бронирование принадлежит другому пользователю.");
    }

    private IActionResult ToHttp(Result result) => result.Outcome switch
    {
        Outcome.Success => NoContent(),
        Outcome.Missing => Problem(statusCode: 404, detail: result.Message),
        Outcome.Conflict => Problem(statusCode: 409, detail: result.Message),
        _ => Problem(statusCode: 400, detail: result.Message)
    };
}

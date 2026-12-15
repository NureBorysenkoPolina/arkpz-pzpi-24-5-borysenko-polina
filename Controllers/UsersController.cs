using System.Net.Mime;
using Clinic.Api.Data.Entities;
using Clinic.Api.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Api.Controllers;

[ApiController]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/users")]
public sealed class UsersController(ICrudService<AppUser> service) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Get all users")]
    [EndpointDescription("Returns all users resources.")]
    [ProducesResponseType(typeof(IEnumerable<AppUser>), StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    public async Task<ActionResult<IEnumerable<AppUser>>> GetAll(CancellationToken ct) =>
        Ok(await service.GetAllAsync(ct));

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get users by id")]
    [EndpointDescription("Returns a users resource identified by id.")]
    [ProducesResponseType(typeof(AppUser), StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppUser>> GetById(Guid id, CancellationToken ct)
    {
        var entity = await service.GetByIdAsync(id, ct);
        return entity is null ? NotFound() : Ok(entity);
    }

    [HttpPost]
    [EndpointSummary("Create users")]
    [EndpointDescription("Creates a new users resource.")]
    [ProducesResponseType(typeof(AppUser), StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AppUser>> Create(AppUser entity, CancellationToken ct)
    {
        var created = await service.CreateAsync(entity, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [EndpointSummary("Update users")]
    [EndpointDescription("Updates an existing users resource.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, AppUser entity, CancellationToken ct) =>
        await service.UpdateAsync(id, entity, ct) ? NoContent() : NotFound();

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Delete users")]
    [EndpointDescription("Deletes an existing users resource.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        await service.DeleteAsync(id, ct) ? NoContent() : NotFound();
}

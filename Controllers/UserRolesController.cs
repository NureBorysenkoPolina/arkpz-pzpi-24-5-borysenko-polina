using System.Net.Mime;
using Clinic.Api.Data.Entities;
using Clinic.Api.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Api.Controllers;

[ApiController]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/user-roles")]
public sealed class UserRolesController(IUserRoleService service) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Get all user-role links")]
    [EndpointDescription("Returns all links between users and roles.")]
    [ProducesResponseType(typeof(IEnumerable<UserRole>), StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    public async Task<ActionResult<IEnumerable<UserRole>>> GetAll(CancellationToken ct) =>
        Ok(await service.GetAllAsync(ct));

    [HttpGet("{userId:guid}/{roleId:guid}")]
    [EndpointSummary("Get a user-role link")]
    [EndpointDescription("Returns a user-role link identified by userId and roleId.")]
    [ProducesResponseType(typeof(UserRole), StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserRole>> GetById(Guid userId, Guid roleId, CancellationToken ct)
    {
        var link = await service.GetByIdAsync(userId, roleId, ct);
        return link is null ? NotFound() : Ok(link);
    }

    [HttpPost]
    [EndpointSummary("Create a user-role link")]
    [EndpointDescription("Creates a link between an existing user and role.")]
    [ProducesResponseType(typeof(UserRole), StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserRole>> Create(UserRole link, CancellationToken ct)
    {
        var created = await service.CreateAsync(link, ct);
        return CreatedAtAction(nameof(GetById),
            new { userId = created.UserId, roleId = created.RoleId },
            created);
    }

    [HttpDelete("{userId:guid}/{roleId:guid}")]
    [EndpointSummary("Delete a user-role link")]
    [EndpointDescription("Deletes a link between an existing user and role.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid userId, Guid roleId, CancellationToken ct) =>
        await service.DeleteAsync(userId, roleId, ct) ? NoContent() : NotFound();
}

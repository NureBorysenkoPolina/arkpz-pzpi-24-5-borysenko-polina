using System.Net.Mime;
using Clinic.Api.Data.Entities;
using Clinic.Api.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Api.Controllers;

[ApiController]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/maintenance-tasks")]
public sealed class MaintenanceTasksController(ICrudService<MaintenanceTask> service) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Get all maintenance-tasks")]
    [EndpointDescription("Returns all maintenance-tasks resources.")]
    [ProducesResponseType(typeof(IEnumerable<MaintenanceTask>), StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    public async Task<ActionResult<IEnumerable<MaintenanceTask>>> GetAll(CancellationToken ct) =>
        Ok(await service.GetAllAsync(ct));

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get maintenance-tasks by id")]
    [EndpointDescription("Returns a maintenance-tasks resource identified by id.")]
    [ProducesResponseType(typeof(MaintenanceTask), StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MaintenanceTask>> GetById(Guid id, CancellationToken ct)
    {
        var entity = await service.GetByIdAsync(id, ct);
        return entity is null ? NotFound() : Ok(entity);
    }

    [HttpPost]
    [EndpointSummary("Create maintenance-tasks")]
    [EndpointDescription("Creates a new maintenance-tasks resource.")]
    [ProducesResponseType(typeof(MaintenanceTask), StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MaintenanceTask>> Create(MaintenanceTask entity, CancellationToken ct)
    {
        var created = await service.CreateAsync(entity, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [EndpointSummary("Update maintenance-tasks")]
    [EndpointDescription("Updates an existing maintenance-tasks resource.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, MaintenanceTask entity, CancellationToken ct) =>
        await service.UpdateAsync(id, entity, ct) ? NoContent() : NotFound();

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Delete maintenance-tasks")]
    [EndpointDescription("Deletes an existing maintenance-tasks resource.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        await service.DeleteAsync(id, ct) ? NoContent() : NotFound();
}

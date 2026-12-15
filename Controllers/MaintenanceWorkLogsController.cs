using System.Net.Mime;
using Clinic.Api.Data.Entities;
using Clinic.Api.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Api.Controllers;

[ApiController]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/maintenance-work-logs")]
public sealed class MaintenanceWorkLogsController(ICrudService<MaintenanceWorkLog> service) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Get all maintenance-work-logs")]
    [EndpointDescription("Returns all maintenance-work-logs resources.")]
    [ProducesResponseType(typeof(IEnumerable<MaintenanceWorkLog>), StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    public async Task<ActionResult<IEnumerable<MaintenanceWorkLog>>> GetAll(CancellationToken ct) =>
        Ok(await service.GetAllAsync(ct));

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get maintenance-work-logs by id")]
    [EndpointDescription("Returns a maintenance-work-logs resource identified by id.")]
    [ProducesResponseType(typeof(MaintenanceWorkLog), StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MaintenanceWorkLog>> GetById(Guid id, CancellationToken ct)
    {
        var entity = await service.GetByIdAsync(id, ct);
        return entity is null ? NotFound() : Ok(entity);
    }

    [HttpPost]
    [EndpointSummary("Create maintenance-work-logs")]
    [EndpointDescription("Creates a new maintenance-work-logs resource.")]
    [ProducesResponseType(typeof(MaintenanceWorkLog), StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MaintenanceWorkLog>> Create(MaintenanceWorkLog entity, CancellationToken ct)
    {
        var created = await service.CreateAsync(entity, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [EndpointSummary("Update maintenance-work-logs")]
    [EndpointDescription("Updates an existing maintenance-work-logs resource.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, MaintenanceWorkLog entity, CancellationToken ct) =>
        await service.UpdateAsync(id, entity, ct) ? NoContent() : NotFound();

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Delete maintenance-work-logs")]
    [EndpointDescription("Deletes an existing maintenance-work-logs resource.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        await service.DeleteAsync(id, ct) ? NoContent() : NotFound();
}

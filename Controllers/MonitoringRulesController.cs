using System.Net.Mime;
using Clinic.Api.Data.Entities;
using Clinic.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Technician")]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/monitoring-rules")]
public sealed class MonitoringRulesController(ICrudService<MonitoringRule> service) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Get all monitoring-rules")]
    [EndpointDescription("Returns all monitoring-rules resources.")]
    [ProducesResponseType(typeof(IEnumerable<MonitoringRule>), StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    public async Task<ActionResult<IEnumerable<MonitoringRule>>> GetAll(CancellationToken ct) =>
        Ok(await service.GetAllAsync(ct));

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get monitoring-rules by id")]
    [EndpointDescription("Returns a monitoring-rules resource identified by id.")]
    [ProducesResponseType(typeof(MonitoringRule), StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MonitoringRule>> GetById(Guid id, CancellationToken ct)
    {
        var entity = await service.GetByIdAsync(id, ct);
        return entity is null ? NotFound() : Ok(entity);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("Create monitoring-rules")]
    [EndpointDescription("Creates a new monitoring-rules resource.")]
    [ProducesResponseType(typeof(MonitoringRule), StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MonitoringRule>> Create(MonitoringRule entity, CancellationToken ct)
    {
        var created = await service.CreateAsync(entity, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("Update monitoring-rules")]
    [EndpointDescription("Updates an existing monitoring-rules resource.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, MonitoringRule entity, CancellationToken ct) =>
        await service.UpdateAsync(id, entity, ct) ? NoContent() : NotFound();

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("Delete monitoring-rules")]
    [EndpointDescription("Deletes an existing monitoring-rules resource.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        await service.DeleteAsync(id, ct) ? NoContent() : NotFound();
}

using System.Net.Mime;
using Clinic.Api.Data.Entities;
using Clinic.Api.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Api.Controllers;

[ApiController]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/room-utilization-aggregates")]
public sealed class RoomUtilizationAggregatesController(ICrudService<RoomUtilizationAggregate> service) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Get all room-utilization-aggregates")]
    [EndpointDescription("Returns all room-utilization-aggregates resources.")]
    [ProducesResponseType(typeof(IEnumerable<RoomUtilizationAggregate>), StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    public async Task<ActionResult<IEnumerable<RoomUtilizationAggregate>>> GetAll(CancellationToken ct) =>
        Ok(await service.GetAllAsync(ct));

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get room-utilization-aggregates by id")]
    [EndpointDescription("Returns a room-utilization-aggregates resource identified by id.")]
    [ProducesResponseType(typeof(RoomUtilizationAggregate), StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoomUtilizationAggregate>> GetById(Guid id, CancellationToken ct)
    {
        var entity = await service.GetByIdAsync(id, ct);
        return entity is null ? NotFound() : Ok(entity);
    }

    [HttpPost]
    [EndpointSummary("Create room-utilization-aggregates")]
    [EndpointDescription("Creates a new room-utilization-aggregates resource.")]
    [ProducesResponseType(typeof(RoomUtilizationAggregate), StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RoomUtilizationAggregate>> Create(RoomUtilizationAggregate entity, CancellationToken ct)
    {
        var created = await service.CreateAsync(entity, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [EndpointSummary("Update room-utilization-aggregates")]
    [EndpointDescription("Updates an existing room-utilization-aggregates resource.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, RoomUtilizationAggregate entity, CancellationToken ct) =>
        await service.UpdateAsync(id, entity, ct) ? NoContent() : NotFound();

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Delete room-utilization-aggregates")]
    [EndpointDescription("Deletes an existing room-utilization-aggregates resource.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        await service.DeleteAsync(id, ct) ? NoContent() : NotFound();
}

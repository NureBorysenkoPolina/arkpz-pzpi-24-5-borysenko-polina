using System.Net.Mime;
using Clinic.Api.Data.Entities;
using Clinic.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Technician")]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/device-state-events")]
public sealed class DeviceStateEventsController(
    ICrudService<DeviceStateEvent> queryService,
    IDeviceMonitoringService monitoringService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<DeviceStateEvent>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<DeviceStateEvent>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await queryService.GetAllAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(DeviceStateEvent), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeviceStateEvent>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var stateEvent = await queryService.GetByIdAsync(id, cancellationToken);
        return stateEvent is null ? NotFound() : Ok(stateEvent);
    }

    [HttpPost]
    [ProducesResponseType(typeof(DeviceStateEvent), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DeviceStateEvent>> Record(DeviceStateEvent stateEvent, CancellationToken cancellationToken)
    {
        var created = await monitoringService.RecordDeviceStateAsync(stateEvent, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}

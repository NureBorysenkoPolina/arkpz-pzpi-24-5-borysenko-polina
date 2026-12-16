using System.Net.Mime;
using Clinic.Api.Data.Entities;
using Clinic.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Technician")]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/telemetry-readings")]
public sealed class TelemetryReadingsController(
    ICrudService<TelemetryReading> queryService,
    IDeviceMonitoringService monitoringService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<TelemetryReading>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<TelemetryReading>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await queryService.GetAllAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TelemetryReading), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TelemetryReading>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var reading = await queryService.GetByIdAsync(id, cancellationToken);
        return reading is null ? NotFound() : Ok(reading);
    }

    [HttpPost]
    [ProducesResponseType(typeof(TelemetryReading), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TelemetryReading>> Record(TelemetryReading reading, CancellationToken cancellationToken)
    {
        var created = await monitoringService.RecordTelemetryAsync(reading, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}

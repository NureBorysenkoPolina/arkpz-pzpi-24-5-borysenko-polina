using System.Net.Mime;
using Clinic.Api.Data.Entities;
using Clinic.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Technician")]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/maintenance-work-logs")]
public sealed class MaintenanceWorkLogsController(ICrudService<MaintenanceWorkLog> service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<MaintenanceWorkLog>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<MaintenanceWorkLog>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await service.GetAllAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(MaintenanceWorkLog), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MaintenanceWorkLog>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var workLog = await service.GetByIdAsync(id, cancellationToken);
        return workLog is null ? NotFound() : Ok(workLog);
    }
}

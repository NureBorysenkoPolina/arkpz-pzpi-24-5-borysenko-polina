using System.Net.Mime;
using Clinic.Api.Data.Entities;
using Clinic.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/audit-logs")]
public sealed class AuditLogsController(ICrudService<AuditLog> service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<AuditLog>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<AuditLog>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await service.GetAllAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(AuditLog), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuditLog>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var auditLog = await service.GetByIdAsync(id, cancellationToken);
        return auditLog is null ? NotFound() : Ok(auditLog);
    }
}

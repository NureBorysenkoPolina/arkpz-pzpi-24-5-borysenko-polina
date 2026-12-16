using System.Net.Mime;
using Clinic.Api.Data.Entities;
using Clinic.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Technician")]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/technical-alerts")]
public sealed class TechnicalAlertsController(ITechnicalAlertService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<TechnicalAlert>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<TechnicalAlert>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await service.GetAllAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TechnicalAlert), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TechnicalAlert>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var alert = await service.GetByIdAsync(id, cancellationToken);
        return alert is null ? NotFound() : Ok(alert);
    }

    [HttpPost("{id:guid}/acknowledge")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Acknowledge(Guid id, CancellationToken cancellationToken) =>
        await service.AcknowledgeAsync(id, cancellationToken) ? NoContent() : NotFound();

    [HttpPost("{id:guid}/resolve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Resolve(Guid id, CancellationToken cancellationToken) =>
        await service.ResolveAsync(id, cancellationToken) ? NoContent() : NotFound();
}

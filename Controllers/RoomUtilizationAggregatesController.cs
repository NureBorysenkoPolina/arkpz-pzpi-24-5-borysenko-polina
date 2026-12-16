using System.Security.Claims;
using Clinic.Api.Auth;
using Clinic.Api.Data.Entities;
using Clinic.Api.Exceptions;
using Clinic.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Receptionist")]
[Route("api/room-utilization-aggregates")]
public sealed class RoomUtilizationAggregatesController(IRoomUtilizationService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<RoomUtilizationAggregate>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<RoomUtilizationAggregate>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await service.GetAllAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(RoomUtilizationAggregate), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoomUtilizationAggregate>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var aggregate = await service.GetByIdAsync(id, cancellationToken);
        return aggregate is null ? NotFound() : Ok(aggregate);
    }

    [HttpPost("calculate")]
    [ProducesResponseType(typeof(RoomUtilizationAggregate), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoomUtilizationAggregate>> Calculate(
        CalculateRoomUtilizationRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
            throw new BusinessRuleException("The authenticated user identity is invalid.");

        return Ok(await service.CalculateAsync(
            request.RoomId,
            request.PeriodStart,
            request.PeriodEnd,
            actorId,
            cancellationToken));
    }
}

using System.Net.Mime;
using Clinic.Api.Data.Entities;
using Clinic.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Specialist")]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/specialist-availability")]
public sealed class SpecialistAvailabilityController(ICrudService<SpecialistAvailability> service) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Get all specialist-availability")]
    [EndpointDescription("Returns all specialist-availability resources.")]
    [ProducesResponseType(typeof(IEnumerable<SpecialistAvailability>), StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    public async Task<ActionResult<IEnumerable<SpecialistAvailability>>> GetAll(CancellationToken ct) =>
        Ok(await service.GetAllAsync(ct));

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get specialist-availability by id")]
    [EndpointDescription("Returns a specialist-availability resource identified by id.")]
    [ProducesResponseType(typeof(SpecialistAvailability), StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SpecialistAvailability>> GetById(Guid id, CancellationToken ct)
    {
        var entity = await service.GetByIdAsync(id, ct);
        return entity is null ? NotFound() : Ok(entity);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("Create specialist-availability")]
    [EndpointDescription("Creates a new specialist-availability resource.")]
    [ProducesResponseType(typeof(SpecialistAvailability), StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SpecialistAvailability>> Create(SpecialistAvailability entity, CancellationToken ct)
    {
        var created = await service.CreateAsync(entity, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("Update specialist-availability")]
    [EndpointDescription("Updates an existing specialist-availability resource.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, SpecialistAvailability entity, CancellationToken ct) =>
        await service.UpdateAsync(id, entity, ct) ? NoContent() : NotFound();

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("Delete specialist-availability")]
    [EndpointDescription("Deletes an existing specialist-availability resource.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        await service.DeleteAsync(id, ct) ? NoContent() : NotFound();
}

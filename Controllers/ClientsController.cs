using System.Net.Mime;
using Clinic.Api.Data.Entities;
using Clinic.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Receptionist")]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/clients")]
public sealed class ClientsController(ICrudService<Client> service) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Get all clients")]
    [EndpointDescription("Returns all clients resources.")]
    [ProducesResponseType(typeof(IEnumerable<Client>), StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    public async Task<ActionResult<IEnumerable<Client>>> GetAll(CancellationToken ct) =>
        Ok(await service.GetAllAsync(ct));

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get clients by id")]
    [EndpointDescription("Returns a clients resource identified by id.")]
    [ProducesResponseType(typeof(Client), StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Client>> GetById(Guid id, CancellationToken ct)
    {
        var entity = await service.GetByIdAsync(id, ct);
        return entity is null ? NotFound() : Ok(entity);
    }

    [HttpPost]
    [EndpointSummary("Create clients")]
    [EndpointDescription("Creates a new clients resource.")]
    [ProducesResponseType(typeof(Client), StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Client>> Create(Client entity, CancellationToken ct)
    {
        var created = await service.CreateAsync(entity, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [EndpointSummary("Update clients")]
    [EndpointDescription("Updates an existing clients resource.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, Client entity, CancellationToken ct) =>
        await service.UpdateAsync(id, entity, ct) ? NoContent() : NotFound();

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Delete clients")]
    [EndpointDescription("Deletes an existing clients resource.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        await service.DeleteAsync(id, ct) ? NoContent() : NotFound();
}

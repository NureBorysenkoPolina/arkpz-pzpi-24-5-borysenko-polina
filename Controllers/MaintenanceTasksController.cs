using System.Net.Mime;
using System.Security.Claims;
using Clinic.Api.Auth;
using Clinic.Api.Data.Entities;
using Clinic.Api.Exceptions;
using Clinic.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Technician")]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/maintenance-tasks")]
public sealed class MaintenanceTasksController(
    ICrudService<MaintenanceTask> service,
    IMaintenanceWorkflowService workflowService) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Get all maintenance-tasks")]
    [EndpointDescription("Returns all maintenance-tasks resources.")]
    [ProducesResponseType(typeof(IEnumerable<MaintenanceTask>), StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    public async Task<ActionResult<IEnumerable<MaintenanceTask>>> GetAll(CancellationToken ct) =>
        Ok(await service.GetAllAsync(ct));

    [HttpGet("{id:guid}")]
    [EndpointSummary("Get maintenance-tasks by id")]
    [EndpointDescription("Returns a maintenance-tasks resource identified by id.")]
    [ProducesResponseType(typeof(MaintenanceTask), StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MaintenanceTask>> GetById(Guid id, CancellationToken ct)
    {
        var entity = await service.GetByIdAsync(id, ct);
        return entity is null ? NotFound() : Ok(entity);
    }

    [HttpPost]
    [EndpointSummary("Create maintenance-tasks")]
    [EndpointDescription("Creates a new maintenance-tasks resource.")]
    [ProducesResponseType(typeof(MaintenanceTask), StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MaintenanceTask>> Create(MaintenanceTask entity, CancellationToken ct)
    {
        var created = await service.CreateAsync(entity, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
    [EndpointSummary("Update maintenance-tasks")]
    [EndpointDescription("Updates an existing maintenance-tasks resource.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, MaintenanceTask entity, CancellationToken ct) =>
        await service.UpdateAsync(id, entity, ct) ? NoContent() : NotFound();

    [HttpDelete("{id:guid}")]
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
    [EndpointSummary("Delete maintenance-tasks")]
    [EndpointDescription("Deletes an existing maintenance-tasks resource.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        await service.DeleteAsync(id, ct) ? NoContent() : NotFound();

    [HttpPut("{id:guid}/assignee")]
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
    [EndpointSummary("Assign a maintenance task to a technician")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Assign(Guid id, AssignMaintenanceTaskRequest request, CancellationToken ct) =>
        await workflowService.AssignAsync(id, request.UserId, GetActorId(), ct) ? NoContent() : NotFound();

    [HttpPost("{id:guid}/start")]
    [EndpointSummary("Start a maintenance task")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Start(Guid id, CancellationToken ct) =>
        await workflowService.StartAsync(id, GetActorId(), User.IsInRole("Admin"), ct) ? NoContent() : NotFound();

    [HttpPost("{id:guid}/block")]
    [EndpointSummary("Block an in-progress maintenance task")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Block(Guid id, BlockMaintenanceTaskRequest request, CancellationToken ct) =>
        await workflowService.BlockAsync(id, request.Reason, GetActorId(), User.IsInRole("Admin"), ct)
            ? NoContent()
            : NotFound();

    [HttpPost("{id:guid}/complete")]
    [EndpointSummary("Complete a maintenance task")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Complete(Guid id, CompleteMaintenanceTaskRequest request, CancellationToken ct) =>
        await workflowService.CompleteAsync(id, request.CompletionSummary, GetActorId(), User.IsInRole("Admin"), ct)
            ? NoContent()
            : NotFound();

    [HttpPost("{id:guid}/work-logs")]
    [EndpointSummary("Add a maintenance work log")]
    [ProducesResponseType(typeof(MaintenanceWorkLog), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MaintenanceWorkLog>> AddWorkLog(
        Guid id,
        AddMaintenanceWorkLogRequest request,
        CancellationToken ct)
    {
        var workLog = await workflowService.AddWorkLogAsync(
            id, request.Description, request.PerformedAt, GetActorId(), ct);
        return workLog is null
            ? NotFound()
            : Created($"/api/maintenance-work-logs/{workLog.Id}", workLog);
    }

    [HttpPost("/api/technical-alerts/{alertId:guid}/maintenance-task")]
    [EndpointSummary("Create a maintenance task from a technical alert")]
    [ProducesResponseType(typeof(MaintenanceTask), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MaintenanceTask>> CreateFromAlert(Guid alertId, CancellationToken ct)
    {
        var task = await workflowService.CreateFromAlertAsync(alertId, GetActorId(), ct);
        return task is null
            ? NotFound()
            : CreatedAtAction(nameof(GetById), new { id = task.Id }, task);
    }

    private Guid GetActorId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId)
            ? actorId
            : throw new BusinessRuleException("The authenticated user identity is invalid.");
}

using System.Security.Claims;
using Clinic.Api.Data;
using Clinic.Api.Data.Entities;
using Clinic.Api.Exceptions;
using Clinic.Api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Api.Services;

public sealed class MaintenanceWorkflowService(ClinicDbContext db, IHttpContextAccessor httpContextAccessor)
    : IMaintenanceWorkflowService
{
    public async Task<bool> AssignAsync(
        Guid taskId,
        Guid assigneeId,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        var task = await db.MaintenanceTasks.FirstOrDefaultAsync(x => x.Id == taskId, cancellationToken);
        if (task is null)
            return false;
        if (task.Status is "Closed" or "Cancelled")
            throw new BusinessRuleException("A closed or cancelled maintenance task cannot be reassigned.");
        await EnsureTechnicianAsync(assigneeId, cancellationToken);
        task.AssigneeUserId = assigneeId;
        AddAudit(actorId, "Assign", taskId, $"Task assigned to user {assigneeId}");
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> StartAsync(Guid taskId, Guid actorId, bool isAdmin, CancellationToken cancellationToken)
    {
        var task = await db.MaintenanceTasks.FirstOrDefaultAsync(x => x.Id == taskId, cancellationToken);
        if (task is null)
            return false;
        EnsureCanWork(task, actorId, isAdmin);
        if (task.Status is not ("Open" or "Blocked"))
            throw new BusinessRuleException("Only open or blocked tasks can be started.");
        task.Status = "InProgress";
        task.StartedAt ??= DateTime.UtcNow;
        var room = await db.Rooms.FirstAsync(x => x.Id == task.RoomId, cancellationToken);
        if (room.ReadinessStatus.Equals("Ready", StringComparison.OrdinalIgnoreCase))
            room.ReadinessStatus = "Maintenance";
        AddAudit(actorId, "Start", taskId, "Maintenance task started");
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> BlockAsync(
        Guid taskId,
        string reason,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var task = await db.MaintenanceTasks.FirstOrDefaultAsync(x => x.Id == taskId, cancellationToken);
        if (task is null)
            return false;
        EnsureCanWork(task, actorId, isAdmin);
        if (task.Status != "InProgress")
            throw new BusinessRuleException("Only an in-progress task can be blocked.");

        var normalizedReason = RequiredText(reason, "Block reason", 1000);
        task.Status = "Blocked";
        db.MaintenanceWorkLogs.Add(new MaintenanceWorkLog
        {
            Id = Guid.NewGuid(),
            MaintenanceTaskId = task.Id,
            PerformerUserId = actorId,
            PerformedAt = DateTime.UtcNow,
            Description = $"Task blocked: {normalizedReason}"
        });
        AddAudit(actorId, "Block", taskId, normalizedReason);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> CompleteAsync(
        Guid taskId,
        string summary,
        Guid actorId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var task = await db.MaintenanceTasks.FirstOrDefaultAsync(x => x.Id == taskId, cancellationToken);
        if (task is null)
            return false;
        EnsureCanWork(task, actorId, isAdmin);
        if (task.Status != "InProgress")
            throw new BusinessRuleException("Only an in-progress task can be completed.");
        var normalizedSummary = RequiredText(summary, "Completion summary", 2000);
        task.Status = "Closed";
        task.ClosedAt = DateTime.UtcNow;
        task.CompletionSummary = normalizedSummary;
        var room = await db.Rooms.FirstAsync(x => x.Id == task.RoomId, cancellationToken);
        var otherOpenTasks = await db.MaintenanceTasks.AnyAsync(
            x => x.Id != taskId && x.RoomId == task.RoomId && (x.Status == "InProgress" || x.Status == "Blocked"),
            cancellationToken);
        if (!otherOpenTasks && room.ReadinessStatus.Equals("Maintenance", StringComparison.OrdinalIgnoreCase))
            room.ReadinessStatus = "Ready";
        AddAudit(actorId, "Complete", taskId, "Maintenance task completed");
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<MaintenanceWorkLog?> AddWorkLogAsync(
        Guid taskId,
        string description,
        DateTime? performedAt,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        var task = await db.MaintenanceTasks.FirstOrDefaultAsync(x => x.Id == taskId, cancellationToken);
        if (task is null)
            return null;
        EnsureCanWork(task, actorId, IsAdmin());
        if (task.Status is "Closed" or "Cancelled")
            throw new BusinessRuleException("Work logs can only be added to an open task.");
        var normalizedDescription = RequiredText(description, "Work log description", 2000);
        var workTime = performedAt ?? DateTime.UtcNow;
        if (workTime > DateTime.UtcNow.AddMinutes(5))
            throw new BusinessRuleException("Work log time cannot be in the future.");

        var workLog = new MaintenanceWorkLog
        {
            Id = Guid.NewGuid(),
            MaintenanceTaskId = taskId,
            PerformerUserId = actorId,
            PerformedAt = workTime,
            Description = normalizedDescription
        };
        db.MaintenanceWorkLogs.Add(workLog);
        AddAudit(actorId, "AddWorkLog", taskId, "Work log added");
        await db.SaveChangesAsync(cancellationToken);
        return workLog;
    }

    public async Task<MaintenanceTask?> CreateFromAlertAsync(
        Guid alertId,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        var alert = await db.TechnicalAlerts.FirstOrDefaultAsync(x => x.Id == alertId, cancellationToken);
        if (alert is null)
            return null;
        if (alert.MaintenanceTaskId.HasValue)
            throw new BusinessRuleException("A maintenance task is already linked to this alert.");
        if (alert.Status == "Resolved")
            throw new BusinessRuleException("A resolved alert cannot create a maintenance task.");

        var task = new MaintenanceTask
        {
            Id = Guid.NewGuid(),
            RoomId = alert.RoomId,
            Title = $"Investigate: {alert.Type}",
            Description = alert.Description,
            Priority = "High",
            Status = "Open"
        };
        db.MaintenanceTasks.Add(task);
        alert.MaintenanceTaskId = task.Id;
        AddAudit(actorId, "CreateFromAlert", task.Id, $"Created from alert {alert.Id}");
        await db.SaveChangesAsync(cancellationToken);
        return task;
    }

    private async Task EnsureTechnicianAsync(Guid userId, CancellationToken cancellationToken)
    {
        var canBeAssigned = await (from link in db.UserRoles
                                   join role in db.Roles on link.RoleId equals role.Id
                                   where link.UserId == userId &&
                                         (role.Name == "Technician" || role.Name == "Admin")
                                   select link.UserId).AnyAsync(cancellationToken);
        if (!await db.Users.AnyAsync(x => x.Id == userId && x.IsActive, cancellationToken) || !canBeAssigned)
            throw new BusinessRuleException("The assignee must be an active technician or administrator.");
    }

    private static void EnsureCanWork(MaintenanceTask task, Guid actorId, bool isAdmin)
    {
        if (!isAdmin && task.AssigneeUserId != actorId)
            throw new BusinessRuleException("Only the assigned technician or an administrator can work on this task.");
    }

    private bool IsAdmin() =>
        httpContextAccessor.HttpContext?.User.IsInRole("Admin") == true;

    private void AddAudit(Guid actorId, string action, Guid entityId, string summary) =>
        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = actorId,
            Source = "Clinic.Api",
            Action = action,
            EntityType = "MaintenanceTask",
            EntityId = entityId,
            OccurredAt = DateTime.UtcNow,
            ChangeSummary = summary
        });

    private static string RequiredText(string? value, string name, int maximumLength)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (normalized.Length is 0 || normalized.Length > maximumLength)
            throw new BusinessRuleException($"{name} is required and must not exceed {maximumLength} characters.");
        return normalized;
    }
}

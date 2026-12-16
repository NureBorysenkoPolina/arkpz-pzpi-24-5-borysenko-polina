using System.Security.Claims;
using Clinic.Api.Data;
using Clinic.Api.Data.Entities;
using Clinic.Api.Exceptions;
using Clinic.Api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Api.Services;

public sealed class TechnicalAlertService(ClinicDbContext db, IHttpContextAccessor httpContextAccessor)
    : ITechnicalAlertService
{
    public async Task<IReadOnlyList<TechnicalAlert>> GetAllAsync(CancellationToken cancellationToken) =>
        await db.TechnicalAlerts.AsNoTracking().OrderByDescending(x => x.OccurredAt).ToListAsync(cancellationToken);

    public async Task<TechnicalAlert?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await db.TechnicalAlerts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<bool> AcknowledgeAsync(Guid id, CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, "Acknowledged", cancellationToken);

    public Task<bool> ResolveAsync(Guid id, CancellationToken cancellationToken) =>
        ChangeStatusAsync(id, "Resolved", cancellationToken);

    private async Task<bool> ChangeStatusAsync(Guid id, string newStatus, CancellationToken cancellationToken)
    {
        var alert = await db.TechnicalAlerts.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (alert is null)
            return false;

        if (alert.Status.Equals(newStatus, StringComparison.OrdinalIgnoreCase))
            return true;

        var allowed = newStatus == "Acknowledged"
            ? alert.Status.Equals("New", StringComparison.OrdinalIgnoreCase)
            : alert.Status.Equals("New", StringComparison.OrdinalIgnoreCase) ||
              alert.Status.Equals("Acknowledged", StringComparison.OrdinalIgnoreCase);
        if (!allowed)
            throw new BusinessRuleException($"Alert cannot transition from {alert.Status} to {newStatus}.");

        alert.Status = newStatus;
        var principal = httpContextAccessor.HttpContext?.User;
        var userId = Guid.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId)
            ? actorId
            : (Guid?)null;
        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Source = "Clinic.Api",
            Action = newStatus,
            EntityType = "TechnicalAlert",
            EntityId = id,
            OccurredAt = DateTime.UtcNow,
            ChangeSummary = $"Alert status changed to {newStatus}"
        });

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}

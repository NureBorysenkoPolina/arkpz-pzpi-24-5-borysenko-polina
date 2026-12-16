using Clinic.Api.Data;
using Clinic.Api.Data.Entities;
using Clinic.Api.Exceptions;
using Clinic.Api.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Clinic.Api.Services;

public sealed class VisitService(ClinicDbContext db, IHttpContextAccessor httpContextAccessor) : IVisitService
{
    public async Task<IReadOnlyList<Visit>> GetAllAsync(CancellationToken cancellationToken)
    {
        var query = db.Visits.AsNoTracking();
        if (IsSpecialistOnly())
        {
            if (!TryGetActorId(out var actorId))
                return Array.Empty<Visit>();
            query = query.Where(visit => db.Appointments.Any(appointment =>
                appointment.Id == visit.AppointmentId &&
                db.Specialists.Any(specialist =>
                    specialist.Id == appointment.SpecialistId && specialist.UserId == actorId)));
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<Visit?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var query = db.Visits.AsNoTracking().Where(x => x.Id == id);
        if (IsSpecialistOnly())
        {
            if (!TryGetActorId(out var actorId))
                return null;
            query = query.Where(visit => db.Appointments.Any(appointment =>
                appointment.Id == visit.AppointmentId &&
                db.Specialists.Any(specialist =>
                    specialist.Id == appointment.SpecialistId && specialist.UserId == actorId)));
        }

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Visit> CreateAsync(Visit visit, CancellationToken cancellationToken)
    {
        var appointment = await db.Appointments.FirstOrDefaultAsync(x => x.Id == visit.AppointmentId, cancellationToken)
            ?? throw new BusinessRuleException("The selected appointment does not exist.");
        if (!await CanAccessAppointmentAsync(visit.AppointmentId, cancellationToken))
            throw new AccessDeniedException("Specialists can only record visits for their own appointments.");

        if (!appointment.Status.Equals("Scheduled", StringComparison.OrdinalIgnoreCase) &&
            !appointment.Status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException("A visit can only be created for an active appointment.");
        }

        if (await db.Visits.AnyAsync(x => x.AppointmentId == visit.AppointmentId, cancellationToken))
            throw new BusinessRuleException("A visit already exists for this appointment.");
        if (visit.OccurredAt > DateTime.UtcNow.AddMinutes(5))
            throw new BusinessRuleException("Visit time cannot be in the future.");
        if (visit.Summary?.Length > 5000)
            throw new BusinessRuleException("Visit summary cannot exceed 5000 characters.");

        visit.Id = Guid.NewGuid();
        visit.Status = "InProgress";
        visit.OccurredAt = visit.OccurredAt ?? DateTime.UtcNow;
        db.Visits.Add(visit);
        appointment.Status = "InProgress";
        AddAudit("Create", visit.Id, $"Visit started for appointment {appointment.Id}");
        await db.SaveChangesAsync(cancellationToken);

        return visit;
    }

    public async Task<bool> UpdateAsync(Guid id, Visit visit, CancellationToken cancellationToken)
    {
        var existing = await db.Visits.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (existing is null)
            return false;
        if (!await CanAccessAppointmentAsync(existing.AppointmentId, cancellationToken))
            return false;

        if (existing.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException("A completed visit cannot be modified.");

        visit.Id = id;
        visit.AppointmentId = existing.AppointmentId;
        visit.Status = existing.Status;
        visit.OccurredAt = existing.OccurredAt;
        if (visit.Summary?.Length > 5000)
            throw new BusinessRuleException("Visit summary cannot exceed 5000 characters.");
        db.Entry(existing).CurrentValues.SetValues(visit);
        AddAudit("Update", id, "Visit details updated");
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> CompleteAsync(Guid id, string? summary, CancellationToken cancellationToken)
    {
        var visit = await db.Visits.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (visit is null)
        {
            return false;
        }
        if (!await CanAccessAppointmentAsync(visit.AppointmentId, cancellationToken))
            return false;

        if (visit.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException("The visit is already completed.");

        visit.Status = "Completed";
        visit.OccurredAt ??= DateTime.UtcNow;
        visit.Summary = string.IsNullOrWhiteSpace(summary) ? visit.Summary : summary.Trim();
        if (visit.Summary?.Length > 5000)
            throw new BusinessRuleException("Visit summary cannot exceed 5000 characters.");
        var appointment = await db.Appointments.FirstOrDefaultAsync(x => x.Id == visit.AppointmentId, cancellationToken)
            ?? throw new InvalidOperationException("The visit references a missing appointment.");
        appointment.Status = "Completed";
        AddAudit("Complete", id, "Visit completed");
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var visit = await db.Visits.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (visit is null)
        {
            return false;
        }
        if (!await CanAccessAppointmentAsync(visit.AppointmentId, cancellationToken))
            return false;

        throw new BusinessRuleException("Visit records cannot be deleted.");
    }

    private async Task<bool> CanAccessAppointmentAsync(Guid appointmentId, CancellationToken cancellationToken)
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user?.IsInRole("Admin") == true || user?.IsInRole("Receptionist") == true)
            return true;
        if (user?.IsInRole("Specialist") != true || !TryGetActorId(out var actorId))
            return false;

        return await (from appointment in db.Appointments
                      join specialist in db.Specialists on appointment.SpecialistId equals specialist.Id
                      where appointment.Id == appointmentId && specialist.UserId == actorId
                      select appointment.Id).AnyAsync(cancellationToken);
    }

    private bool IsSpecialistOnly()
    {
        var user = httpContextAccessor.HttpContext?.User;
        return user?.IsInRole("Specialist") == true &&
               user.IsInRole("Admin") == false &&
               user.IsInRole("Receptionist") == false;
    }

    private bool TryGetActorId(out Guid actorId) =>
        Guid.TryParse(
            httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier),
            out actorId);

    private void AddAudit(string action, Guid entityId, string summary)
    {
        var principal = httpContextAccessor.HttpContext?.User;
        var userId = Guid.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : (Guid?)null;

        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Source = "Clinic.Api",
            Action = action,
            EntityType = "Visit",
            EntityId = entityId,
            OccurredAt = DateTime.UtcNow,
            ChangeSummary = summary
        });
    }
}

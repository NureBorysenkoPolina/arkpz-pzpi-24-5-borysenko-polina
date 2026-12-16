using Clinic.Api.Data;
using Clinic.Api.Data.Entities;
using Clinic.Api.Exceptions;
using Clinic.Api.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Security.Claims;

namespace Clinic.Api.Services;

public sealed class AppointmentService(
    ClinicDbContext db,
    IHttpContextAccessor httpContextAccessor) : IAppointmentService
{
    private static readonly HashSet<string> AllowedStatuses =
        new(StringComparer.OrdinalIgnoreCase) { "Scheduled", "Confirmed", "InProgress", "Completed", "Cancelled" };

    public async Task<IReadOnlyList<Appointment>> GetAllAsync(CancellationToken cancellationToken)
    {
        var query = db.Appointments.AsNoTracking();
        if (IsSpecialistOnly())
        {
            if (!TryGetActorId(out var specialistUserId))
                return Array.Empty<Appointment>();
            query = query.Where(appointment => db.Specialists.Any(
                specialist => specialist.Id == appointment.SpecialistId && specialist.UserId == specialistUserId));
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<Appointment?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var query = db.Appointments.AsNoTracking().Where(x => x.Id == id);
        if (IsSpecialistOnly())
        {
            if (!TryGetActorId(out var specialistUserId))
                return null;
            query = query.Where(appointment => db.Specialists.Any(
                specialist => specialist.Id == appointment.SpecialistId && specialist.UserId == specialistUserId));
        }

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Appointment> CreateAsync(Appointment appointment, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(appointment.Status) &&
            !appointment.Status.Equals("Scheduled", StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException("New appointments must start in Scheduled status.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await ValidateAsync(appointment, null, cancellationToken);

        appointment.Id = Guid.NewGuid();
        appointment.Status = NormalizeStatus(appointment.Status);
        db.Appointments.Add(appointment);
        AddAudit("Create", "Appointment", appointment.Id, $"Scheduled {appointment.StartsAt:O}-{appointment.EndsAt:O}");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return appointment;
    }

    public async Task<bool> UpdateAsync(Guid id, Appointment appointment, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var existing = await db.Appointments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (existing is null)
        {
            return false;
        }

        if (!NormalizeStatus(appointment.Status).Equals(existing.Status, StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException("Change appointment status through the confirm, cancel, or visit workflow.");

        await ValidateAsync(appointment, id, cancellationToken);
        appointment.Id = id;
        appointment.Status = existing.Status;

        db.Entry(existing).CurrentValues.SetValues(appointment);
        AddAudit("Update", "Appointment", id, "Appointment details updated");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    public async Task<bool> ConfirmAsync(Guid id, CancellationToken cancellationToken)
    {
        var appointment = await db.Appointments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (appointment is null)
            return false;
        if (!appointment.Status.Equals("Scheduled", StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException("Only scheduled appointments can be confirmed.");

        appointment.Status = "Confirmed";
        AddAudit("Confirm", "Appointment", id, "Appointment confirmed");
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> CancelAsync(Guid id, CancellationToken cancellationToken)
    {
        var appointment = await db.Appointments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (appointment is null)
        {
            return false;
        }

        if (appointment.Status is "InProgress" or "Completed" or "Cancelled")
            throw new BusinessRuleException("An in-progress, completed, or already cancelled appointment cannot be cancelled.");

        appointment.Status = "Cancelled";
        AddAudit("Cancel", "Appointment", id, "Appointment cancelled");
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var appointment = await db.Appointments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (appointment is null)
        {
            return false;
        }

        if (await db.Visits.AnyAsync(x => x.AppointmentId == id, cancellationToken))
        {
            throw new BusinessRuleException("An appointment with a visit cannot be deleted.");
        }
        if (appointment.Status is "InProgress" or "Completed")
            throw new BusinessRuleException("An in-progress or completed appointment cannot be deleted.");

        db.Appointments.Remove(appointment);
        AddAudit("Delete", "Appointment", id, "Appointment deleted");
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    private async Task ValidateAsync(Appointment appointment, Guid? excludedId, CancellationToken cancellationToken)
    {
        if (appointment.EndsAt <= appointment.StartsAt)
        {
            throw new BusinessRuleException("Appointment end time must be later than start time.");
        }

        if (!AllowedStatuses.Contains(NormalizeStatus(appointment.Status)))
        {
            throw new BusinessRuleException("Invalid appointment status.");
        }

        if (!await db.Clients.AnyAsync(x => x.Id == appointment.ClientId, cancellationToken))
            throw new BusinessRuleException("The selected client does not exist.");

        var specialist = await db.Specialists.FirstOrDefaultAsync(x => x.Id == appointment.SpecialistId, cancellationToken);
        if (specialist is null)
            throw new BusinessRuleException("The selected specialist does not exist.");
        if (!specialist.IsActive)
            throw new BusinessRuleException("The selected specialist is inactive.");

        var service = await db.Services.FirstOrDefaultAsync(x => x.Id == appointment.ServiceId, cancellationToken);
        if (service is null)
            throw new BusinessRuleException("The selected service does not exist.");
        if (!service.IsActive || !service.IsApproved)
            throw new BusinessRuleException("The selected service is not active and approved.");

        var room = await db.Rooms.FirstOrDefaultAsync(x => x.Id == appointment.RoomId, cancellationToken);
        if (room is null)
            throw new BusinessRuleException("The selected room does not exist.");
        if (!room.ReadinessStatus.Equals("Ready", StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException("The selected room is not ready.");

        var hasAvailability = await db.SpecialistAvailabilities.AnyAsync(x =>
            x.SpecialistId == appointment.SpecialistId &&
            x.Type.ToUpper() == "WORKING" &&
            x.StartsAt <= appointment.StartsAt &&
            x.EndsAt >= appointment.EndsAt, cancellationToken);
        if (!hasAvailability)
            throw new BusinessRuleException("The specialist is not available during the requested time.");

        var specialistConflict = await db.Appointments.AnyAsync(x =>
            (!excludedId.HasValue || x.Id != excludedId.Value) &&
            x.SpecialistId == appointment.SpecialistId &&
            x.Status != "Cancelled" && x.Status != "Completed" &&
            appointment.StartsAt < x.EndsAt &&
            appointment.EndsAt > x.StartsAt, cancellationToken);
        if (specialistConflict)
            throw new BusinessRuleException("The specialist already has an appointment at this time.");

        var roomConflict = await db.Appointments.AnyAsync(x =>
            (!excludedId.HasValue || x.Id != excludedId.Value) &&
            x.RoomId == appointment.RoomId &&
            x.Status != "Cancelled" && x.Status != "Completed" &&
            appointment.StartsAt < x.EndsAt &&
            appointment.EndsAt > x.StartsAt, cancellationToken);
        if (roomConflict)
            throw new BusinessRuleException("The room is already booked at this time.");
    }

    private static string NormalizeStatus(string status)
    {
        var match = AllowedStatuses.FirstOrDefault(x =>
            x.Equals(status?.Trim(), StringComparison.OrdinalIgnoreCase));
        return match ?? string.Empty;
    }

    private void AddAudit(string action, string entityType, Guid entityId, string summary)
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
            EntityType = entityType,
            EntityId = entityId,
            OccurredAt = DateTime.UtcNow,
            ChangeSummary = summary
        });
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
}

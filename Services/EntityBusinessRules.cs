using Clinic.Api.Data;
using Clinic.Api.Data.Entities;
using Clinic.Api.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Api.Services;

public sealed class EntityBusinessRules(ClinicDbContext db)
{
    private static readonly string[] AvailabilityTypes = ["Working", "Unavailable", "Leave"];
    private static readonly string[] RoomReadinessStates = ["Unknown", "Ready", "Unavailable", "Maintenance"];
    private static readonly string[] DeviceStates = ["Unknown", "Online", "Offline", "Maintenance"];
    private static readonly string[] TaskPriorities = ["Low", "Medium", "High", "Urgent"];
    private static readonly string[] TaskStatuses = ["Open", "InProgress", "Blocked", "Closed", "Cancelled"];
    private static readonly string[] DraftStatuses = ["Draft", "Approved", "Rejected", "Applied"];
    private static readonly string[] BuiltInRoles = ["Admin", "Receptionist", "Specialist", "Technician"];

    public async Task ValidateForWriteAsync<TEntity>(TEntity entity, Guid? id, CancellationToken cancellationToken)
        where TEntity : class, IEntity
    {
        switch (entity)
        {
            case Client client:
                await ValidateClientAsync(client, id, cancellationToken);
                break;
            case Specialist specialist:
                await ValidateSpecialistAsync(specialist, id, cancellationToken);
                break;
            case ClinicService clinicService:
                await ValidateServiceAsync(clinicService, id, cancellationToken);
                break;
            case Room room:
                await ValidateRoomAsync(room, id, cancellationToken);
                break;
            case SpecialistAvailability availability:
                await ValidateAvailabilityAsync(availability, id, cancellationToken);
                break;
            case Device device:
                await ValidateDeviceAsync(device, id, cancellationToken);
                break;
            case Sensor sensor:
                await ValidateSensorAsync(sensor, id, cancellationToken);
                break;
            case TelemetryReading:
                throw new BusinessRuleException("Record telemetry through the device monitoring workflow.");
            case DeviceStateEvent:
                throw new BusinessRuleException("Record device state through the device monitoring workflow.");
            case MonitoringRule rule:
                await ValidateMonitoringRuleAsync(rule, cancellationToken);
                break;
            case MaintenanceTask task:
                await ValidateMaintenanceTaskAsync(task, id, cancellationToken);
                break;
            case MaintenanceWorkLog:
                throw new BusinessRuleException("Add work logs through the maintenance task workflow.");
            case TechnicalAlert:
                throw new BusinessRuleException("Manage technical alerts through the alert workflow.");
            case RoomUtilizationAggregate:
                throw new BusinessRuleException("Room utilization aggregates are calculated by the reporting workflow.");
            case LLMDraft draft:
                await ValidateDraftAsync(draft, id, cancellationToken);
                break;
            case Role role:
                await ValidateRoleAsync(role, id, cancellationToken);
                break;
            case AuditLog:
                throw new BusinessRuleException("Audit logs are immutable and can only be read.");
            case AppUser:
                throw new BusinessRuleException("Manage accounts through the administration API.");
            case Appointment:
                throw new BusinessRuleException("Manage appointments through the appointment workflow API.");
            case Visit:
                throw new BusinessRuleException("Manage visits through the visit workflow API.");
        }
    }

    public async Task ValidateForDeleteAsync<TEntity>(TEntity entity, CancellationToken cancellationToken)
        where TEntity : class, IEntity
    {
        switch (entity)
        {
            case AppUser:
                throw new BusinessRuleException("Accounts cannot be deleted; deactivate them instead.");
            case AuditLog:
                throw new BusinessRuleException("Audit logs cannot be deleted.");
            case Appointment appointment when await db.Visits.AnyAsync(x => x.AppointmentId == appointment.Id, cancellationToken):
                throw new BusinessRuleException("An appointment with a visit cannot be deleted.");
            case Visit:
                throw new BusinessRuleException("Visit records cannot be deleted.");
            case Client client when await db.Appointments.AnyAsync(x => x.ClientId == client.Id, cancellationToken):
                throw new BusinessRuleException("A client with appointment history cannot be deleted.");
            case Specialist specialist when await db.Appointments.AnyAsync(x => x.SpecialistId == specialist.Id, cancellationToken):
                throw new BusinessRuleException("A specialist with appointment history cannot be deleted.");
            case Specialist specialist when await db.SpecialistAvailabilities.AnyAsync(x => x.SpecialistId == specialist.Id, cancellationToken):
                throw new BusinessRuleException("A specialist with availability records cannot be deleted.");
            case ClinicService service when await db.Appointments.AnyAsync(x => x.ServiceId == service.Id, cancellationToken):
                throw new BusinessRuleException("A service with appointment history cannot be deleted.");
            case Room room when await db.Appointments.AnyAsync(x => x.RoomId == room.Id, cancellationToken):
                throw new BusinessRuleException("A room with appointment history cannot be deleted.");
            case Room room when await db.Devices.AnyAsync(x => x.RoomId == room.Id, cancellationToken):
                throw new BusinessRuleException("A room containing devices cannot be deleted.");
            case Room room when await db.MonitoringRules.AnyAsync(x => x.RoomId == room.Id, cancellationToken):
                throw new BusinessRuleException("A room with monitoring rules cannot be deleted.");
            case Room room when await db.MaintenanceTasks.AnyAsync(x => x.RoomId == room.Id, cancellationToken):
                throw new BusinessRuleException("A room with maintenance history cannot be deleted.");
            case Room room when await db.TechnicalAlerts.AnyAsync(x => x.RoomId == room.Id, cancellationToken):
                throw new BusinessRuleException("A room with technical alerts cannot be deleted.");
            case Room room when await db.RoomUtilizationAggregates.AnyAsync(x => x.RoomId == room.Id, cancellationToken):
                throw new BusinessRuleException("A room with utilization records cannot be deleted.");
            case Device device when await db.Sensors.AnyAsync(x => x.DeviceId == device.Id, cancellationToken):
                throw new BusinessRuleException("A device with sensors cannot be deleted.");
            case Device device when await db.DeviceStateEvents.AnyAsync(x => x.DeviceId == device.Id, cancellationToken):
                throw new BusinessRuleException("A device with state history cannot be deleted.");
            case Device device when await db.TechnicalAlerts.AnyAsync(x => x.DeviceId == device.Id, cancellationToken):
                throw new BusinessRuleException("A device referenced by technical alerts cannot be deleted.");
            case Sensor sensor when await db.TelemetryReadings.AnyAsync(x => x.SensorId == sensor.Id, cancellationToken):
                throw new BusinessRuleException("A sensor with telemetry history cannot be deleted.");
            case Sensor sensor when await db.MonitoringRules.AnyAsync(x => x.SensorId == sensor.Id, cancellationToken):
                throw new BusinessRuleException("A sensor referenced by monitoring rules cannot be deleted.");
            case Sensor sensor when await db.TechnicalAlerts.AnyAsync(x => x.SensorId == sensor.Id, cancellationToken):
                throw new BusinessRuleException("A sensor referenced by technical alerts cannot be deleted.");
            case MaintenanceTask task when await db.MaintenanceWorkLogs.AnyAsync(x => x.MaintenanceTaskId == task.Id, cancellationToken):
                throw new BusinessRuleException("A maintenance task with work logs cannot be deleted.");
            case MaintenanceTask task when await db.TechnicalAlerts.AnyAsync(x => x.MaintenanceTaskId == task.Id, cancellationToken):
                throw new BusinessRuleException("A maintenance task referenced by alerts cannot be deleted.");
            case MaintenanceTask task when await db.LLMDrafts.AnyAsync(x => x.MaintenanceTaskId == task.Id, cancellationToken):
                throw new BusinessRuleException("A maintenance task referenced by drafts cannot be deleted.");
            case TelemetryReading reading when await db.TechnicalAlerts.AnyAsync(x => x.ReadingId == reading.Id, cancellationToken):
                throw new BusinessRuleException("A telemetry reading referenced by an alert cannot be deleted.");
            case DeviceStateEvent:
            case RoomUtilizationAggregate:
            case TechnicalAlert:
            case TelemetryReading:
                throw new BusinessRuleException("Operational history records cannot be deleted.");
            case Role role when !BuiltInRoles.Contains(role.Name, StringComparer.OrdinalIgnoreCase):
                if (await db.UserRoles.AnyAsync(x => x.RoleId == role.Id, cancellationToken))
                    throw new BusinessRuleException("A role assigned to users cannot be deleted.");
                break;
            case Role:
                throw new BusinessRuleException("Built-in system roles cannot be deleted.");
            case LLMDraft draft when !draft.Status.Equals("Draft", StringComparison.OrdinalIgnoreCase):
                throw new BusinessRuleException("Only draft documents can be deleted.");
        }
    }

    private async Task ValidateClientAsync(Client client, Guid? id, CancellationToken cancellationToken)
    {
        client.FirstName = RequiredText(client.FirstName, "First name", 100);
        client.LastName = RequiredText(client.LastName, "Last name", 100);
        if (client.Email is not null)
            client.Email = OptionalEmail(client.Email);
        if (client.Phone is not null)
        {
            client.Phone = client.Phone.Trim();
            if (client.Phone.Length > 30)
                throw new BusinessRuleException("Phone number cannot exceed 30 characters.");
        }
        if (!string.IsNullOrEmpty(client.Email) &&
            await db.Clients.AnyAsync(x => (!id.HasValue || x.Id != id.Value) && x.Email == client.Email, cancellationToken))
            throw new BusinessRuleException("A client with this email already exists.");
    }

    private async Task ValidateSpecialistAsync(Specialist specialist, Guid? id, CancellationToken cancellationToken)
    {
        specialist.DisplayName = RequiredText(specialist.DisplayName, "Display name", 200);
        specialist.Specialization = RequiredText(specialist.Specialization, "Specialization", 150);
        var user = await db.Users.FirstOrDefaultAsync(x => x.Id == specialist.UserId, cancellationToken)
            ?? throw new BusinessRuleException("The selected specialist user does not exist.");
        if (!user.IsActive)
            throw new BusinessRuleException("An inactive user cannot be assigned as a specialist.");
        if (!await (from link in db.UserRoles
                    join role in db.Roles on link.RoleId equals role.Id
                    where link.UserId == specialist.UserId && role.Name == "Specialist"
                    select link.UserId).AnyAsync(cancellationToken))
            throw new BusinessRuleException("The user must have the Specialist role.");
        if (await db.Specialists.AnyAsync(x => (!id.HasValue || x.Id != id.Value) && x.UserId == specialist.UserId, cancellationToken))
            throw new BusinessRuleException("This user is already registered as a specialist.");
    }

    private async Task ValidateServiceAsync(ClinicService service, Guid? id, CancellationToken cancellationToken)
    {
        service.Name = RequiredText(service.Name, "Service name", 200);
        service.Description = service.Description?.Trim() ?? string.Empty;
        if (service.Description.Length > 2000)
            throw new BusinessRuleException("Service description cannot exceed 2000 characters.");
        if (await db.Services.AnyAsync(x => (!id.HasValue || x.Id != id.Value) && x.Name == service.Name, cancellationToken))
            throw new BusinessRuleException("A service with this name already exists.");
    }

    private async Task ValidateRoomAsync(Room room, Guid? id, CancellationToken cancellationToken)
    {
        room.Name = RequiredText(room.Name, "Room name", 100);
        room.Location = RequiredText(room.Location, "Room location", 200);
        room.ReadinessStatus = NormalizeChoice(room.ReadinessStatus, RoomReadinessStates, "room readiness status");
        if (await db.Rooms.AnyAsync(x => (!id.HasValue || x.Id != id.Value) && x.Name == room.Name, cancellationToken))
            throw new BusinessRuleException("A room with this name already exists.");
        if (id.HasValue)
        {
            var existing = await db.Rooms.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (existing?.ReadinessStatus.Equals("Maintenance", StringComparison.OrdinalIgnoreCase) == true &&
                room.ReadinessStatus != existing.ReadinessStatus)
                throw new BusinessRuleException("Room readiness cannot be changed while maintenance is in progress.");
        }
    }

    private async Task ValidateAvailabilityAsync(SpecialistAvailability availability, Guid? id, CancellationToken cancellationToken)
    {
        if (availability.EndsAt <= availability.StartsAt)
            throw new BusinessRuleException("Availability end time must be later than start time.");
        availability.Type = NormalizeChoice(availability.Type, AvailabilityTypes, "availability type");
        if (!await db.Specialists.AnyAsync(x => x.Id == availability.SpecialistId && x.IsActive, cancellationToken))
            throw new BusinessRuleException("Availability must belong to an active specialist.");
        if (await db.SpecialistAvailabilities.AnyAsync(x =>
                (!id.HasValue || x.Id != id.Value) && x.SpecialistId == availability.SpecialistId &&
                availability.StartsAt < x.EndsAt && availability.EndsAt > x.StartsAt,
                cancellationToken))
            throw new BusinessRuleException("Specialist availability periods cannot overlap.");
    }

    private async Task ValidateDeviceAsync(Device device, Guid? id, CancellationToken cancellationToken)
    {
        device.ExternalId = RequiredText(device.ExternalId, "External device id", 100);
        device.Type = RequiredText(device.Type, "Device type", 100);
        device.ConnectionStatus = NormalizeChoice(device.ConnectionStatus, DeviceStates, "device connection status");
        if (!await db.Rooms.AnyAsync(x => x.Id == device.RoomId, cancellationToken))
            throw new BusinessRuleException("The selected room does not exist.");
        if (await db.Devices.AnyAsync(x => (!id.HasValue || x.Id != id.Value) && x.ExternalId == device.ExternalId, cancellationToken))
            throw new BusinessRuleException("A device with this external id already exists.");
    }

    private async Task ValidateSensorAsync(Sensor sensor, Guid? id, CancellationToken cancellationToken)
    {
        sensor.Type = RequiredText(sensor.Type, "Sensor type", 100);
        sensor.Unit = RequiredText(sensor.Unit, "Sensor unit", 20);
        if (!await db.Devices.AnyAsync(x => x.Id == sensor.DeviceId, cancellationToken))
            throw new BusinessRuleException("The selected device does not exist.");
        if (await db.Sensors.AnyAsync(x =>
                (!id.HasValue || x.Id != id.Value) && x.DeviceId == sensor.DeviceId && x.Type == sensor.Type,
                cancellationToken))
            throw new BusinessRuleException("This sensor type is already registered for the device.");
    }

    private async Task ValidateMonitoringRuleAsync(MonitoringRule rule, CancellationToken cancellationToken)
    {
        rule.Metric = RequiredText(rule.Metric, "Monitoring metric", 100);
        if (rule.MinValue is null && rule.MaxValue is null)
            throw new BusinessRuleException("A monitoring rule must have a minimum or maximum threshold.");
        if (rule.MinValue.HasValue && rule.MaxValue.HasValue && rule.MinValue >= rule.MaxValue)
            throw new BusinessRuleException("Minimum threshold must be lower than maximum threshold.");
        if (!await db.Rooms.AnyAsync(x => x.Id == rule.RoomId, cancellationToken))
            throw new BusinessRuleException("The selected room does not exist.");
        if (rule.SensorId.HasValue)
        {
            var sensorRoomId = await db.Sensors
                .Where(x => x.Id == rule.SensorId.Value)
                .Join(db.Devices, sensor => sensor.DeviceId, device => device.Id, (_, device) => (Guid?)device.RoomId)
                .FirstOrDefaultAsync(cancellationToken);
            if (sensorRoomId is null || sensorRoomId.Value != rule.RoomId)
                throw new BusinessRuleException("The selected sensor must belong to the monitoring rule room.");
        }
    }

    private async Task ValidateMaintenanceTaskAsync(MaintenanceTask task, Guid? id, CancellationToken cancellationToken)
    {
        task.Title = RequiredText(task.Title, "Maintenance title", 200);
        task.Description = task.Description?.Trim() ?? string.Empty;
        if (task.Description.Length > 4000)
            throw new BusinessRuleException("Maintenance description cannot exceed 4000 characters.");
        task.Priority = NormalizeChoice(task.Priority, TaskPriorities, "maintenance priority");
        task.Status = NormalizeChoice(task.Status, TaskStatuses, "maintenance status");
        if (!id.HasValue && task.Status != "Open")
            throw new BusinessRuleException("New maintenance tasks must start in Open status.");
        if (!await db.Rooms.AnyAsync(x => x.Id == task.RoomId, cancellationToken))
            throw new BusinessRuleException("The selected room does not exist.");
        if (task.AssigneeUserId.HasValue)
        {
            var canBeAssigned = await (from user in db.Users
                                       join link in db.UserRoles on user.Id equals link.UserId
                                       join role in db.Roles on link.RoleId equals role.Id
                                       where user.Id == task.AssigneeUserId && user.IsActive &&
                                             (role.Name == "Admin" || role.Name == "Technician")
                                       select user.Id).AnyAsync(cancellationToken);
            if (!canBeAssigned)
                throw new BusinessRuleException("The assignee must be an active technician or administrator.");
        }
        if (task.Status == "Closed")
        {
            task.ClosedAt ??= DateTime.UtcNow;
            task.CompletionSummary = RequiredText(task.CompletionSummary, "Completion summary", 2000);
        }
        else
        {
            task.ClosedAt = null;
            task.CompletionSummary = null;
        }

        if (id.HasValue)
        {
            var existing = await db.MaintenanceTasks.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (existing is not null && !CanTransitionTask(existing.Status, task.Status))
                throw new BusinessRuleException($"Maintenance task cannot transition from {existing.Status} to {task.Status}.");
            if (existing is not null &&
                (existing.Status != task.Status ||
                 existing.AssigneeUserId != task.AssigneeUserId ||
                 existing.StartedAt != task.StartedAt ||
                 existing.ClosedAt != task.ClosedAt))
                throw new BusinessRuleException("Change task assignment or status through the maintenance workflow endpoints.");
        }
    }

    private async Task ValidateDraftAsync(LLMDraft draft, Guid? id, CancellationToken cancellationToken)
    {
        draft.Type = RequiredText(draft.Type, "Draft type", 100);
        draft.Content = RequiredText(draft.Content, "Draft content", 100_000);
        draft.Status = NormalizeChoice(draft.Status, DraftStatuses, "draft status");
        if (!id.HasValue && draft.Status != "Draft")
            throw new BusinessRuleException("New LLM drafts must start in Draft status.");
        if (draft.AppointmentId.HasValue && draft.MaintenanceTaskId.HasValue)
            throw new BusinessRuleException("A draft can be linked to an appointment or maintenance task, not both.");
        if (!await db.Users.AnyAsync(x => x.Id == draft.RequestedByUserId && x.IsActive, cancellationToken))
            throw new BusinessRuleException("The requesting user must be active.");
        if (draft.AppointmentId.HasValue && !await db.Appointments.AnyAsync(x => x.Id == draft.AppointmentId, cancellationToken))
            throw new BusinessRuleException("The linked appointment does not exist.");
        if (draft.MaintenanceTaskId.HasValue && !await db.MaintenanceTasks.AnyAsync(x => x.Id == draft.MaintenanceTaskId, cancellationToken))
            throw new BusinessRuleException("The linked maintenance task does not exist.");
        if (id.HasValue)
        {
            var existing = await db.LLMDrafts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (existing is not null && !CanTransitionDraft(existing.Status, draft.Status))
                throw new BusinessRuleException($"Draft cannot transition from {existing.Status} to {draft.Status}.");
            if (existing is not null)
                draft.CreatedAt = existing.CreatedAt;
        }
        else
        {
            draft.CreatedAt = DateTime.UtcNow;
        }
    }

    private async Task ValidateRoleAsync(Role role, Guid? id, CancellationToken cancellationToken)
    {
        role.Name = RequiredText(role.Name, "Role name", 100);
        if (!BuiltInRoles.Contains(role.Name, StringComparer.OrdinalIgnoreCase))
            throw new BusinessRuleException("Only the built-in system roles may be created.");
        role.Name = BuiltInRoles.First(x => x.Equals(role.Name, StringComparison.OrdinalIgnoreCase));
        if (await db.Roles.AnyAsync(x => (!id.HasValue || x.Id != id.Value) && x.Name == role.Name, cancellationToken))
            throw new BusinessRuleException("This role already exists.");
        if (id.HasValue && await db.Roles.AnyAsync(x => x.Id == id && x.Name != role.Name, cancellationToken))
            throw new BusinessRuleException("Built-in role names cannot be changed.");
    }

    private static string RequiredText(string? value, string name, int maximumLength)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (normalized.Length == 0 || normalized.Length > maximumLength)
            throw new BusinessRuleException($"{name} is required and must not exceed {maximumLength} characters.");
        return normalized;
    }

    private static string NormalizeChoice(string? value, IReadOnlyCollection<string> choices, string name)
    {
        var match = choices.FirstOrDefault(x => x.Equals(value?.Trim(), StringComparison.OrdinalIgnoreCase));
        return match ?? throw new BusinessRuleException($"Invalid {name}. Allowed values: {string.Join(", ", choices)}.");
    }

    private static string OptionalEmail(string value)
    {
        var normalized = value.Trim().ToLowerInvariant();
        if (normalized.Length == 0)
            return string.Empty;
        return AdministrationService.NormalizeEmail(normalized);
    }

    private static bool CanTransitionTask(string current, string next) => current switch
    {
        "Open" => next is "Open" or "InProgress" or "Blocked" or "Closed" or "Cancelled",
        "InProgress" => next is "InProgress" or "Blocked" or "Closed" or "Cancelled",
        "Blocked" => next is "Blocked" or "InProgress" or "Cancelled",
        _ => current == next
    };

    private static bool CanTransitionDraft(string current, string next) => current switch
    {
        "Draft" => next is "Draft" or "Approved" or "Rejected",
        "Approved" => next is "Approved" or "Applied",
        "Rejected" => next == "Rejected",
        _ => current == next
    };
}

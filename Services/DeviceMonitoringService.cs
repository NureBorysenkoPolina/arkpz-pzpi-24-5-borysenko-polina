using System.Security.Claims;
using Clinic.Api.Data;
using Clinic.Api.Data.Entities;
using Clinic.Api.Exceptions;
using Clinic.Api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Api.Services;

public sealed class DeviceMonitoringService(ClinicDbContext db, IHttpContextAccessor httpContextAccessor)
    : IDeviceMonitoringService
{
    public async Task<TelemetryReading> RecordTelemetryAsync(
        TelemetryReading reading,
        CancellationToken cancellationToken)
    {
        var sensor = await db.Sensors.FirstOrDefaultAsync(x => x.Id == reading.SensorId, cancellationToken)
            ?? throw new BusinessRuleException("The selected sensor does not exist.");
        if (reading.MeasuredAt == default || reading.MeasuredAt > DateTime.UtcNow.AddMinutes(5))
            throw new BusinessRuleException("A valid telemetry measurement time is required.");
        if (!string.IsNullOrWhiteSpace(reading.Unit) &&
            !reading.Unit.Equals(sensor.Unit, StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException("Telemetry unit must match the sensor unit.");
        if (await db.TelemetryReadings.AnyAsync(x =>
                x.SensorId == reading.SensorId && x.MeasuredAt == reading.MeasuredAt,
                cancellationToken))
            throw new BusinessRuleException("Telemetry has already been recorded for this sensor and time.");

        var device = await db.Devices.FirstAsync(x => x.Id == sensor.DeviceId, cancellationToken);
        reading.Id = Guid.NewGuid();
        reading.Unit = sensor.Unit;
        reading.ReceivedAt = DateTime.UtcNow;
        db.TelemetryReadings.Add(reading);
        device.LastSeenAt = reading.ReceivedAt;
        device.ConnectionStatus = "Online";
        var activeOfflineAlerts = await db.TechnicalAlerts
            .Where(x => x.DeviceId == device.Id && x.Type == "DeviceOffline" &&
                (x.Status == "New" || x.Status == "Acknowledged"))
            .ToListAsync(cancellationToken);
        foreach (var alert in activeOfflineAlerts)
            alert.Status = "Resolved";

        var violatedRules = await db.MonitoringRules
            .Where(x => x.IsActive && x.RoomId == device.RoomId &&
                (!x.SensorId.HasValue || x.SensorId == sensor.Id) &&
                x.Metric == sensor.Type)
            .ToListAsync(cancellationToken);

        foreach (var rule in violatedRules.Where(x =>
                     (x.MinValue.HasValue && reading.Value < x.MinValue.Value) ||
                     (x.MaxValue.HasValue && reading.Value > x.MaxValue.Value)))
        {
            var alertType = $"Threshold:{rule.Metric}";
            var activeAlertExists = await db.TechnicalAlerts.AnyAsync(x =>
                x.SensorId == sensor.Id && x.Type == alertType &&
                (x.Status == "New" || x.Status == "Acknowledged"), cancellationToken);
            if (activeAlertExists)
                continue;

            var threshold = reading.Value < rule.MinValue
                ? $"below minimum {rule.MinValue}"
                : $"above maximum {rule.MaxValue}";
            db.TechnicalAlerts.Add(new TechnicalAlert
            {
                Id = Guid.NewGuid(),
                RoomId = device.RoomId,
                DeviceId = device.Id,
                SensorId = sensor.Id,
                ReadingId = reading.Id,
                Type = alertType,
                Description = $"{rule.Metric} reading {reading.Value} {sensor.Unit} is {threshold}.",
                OccurredAt = reading.MeasuredAt,
                Status = "New"
            });
        }

        AddAudit("Record", "TelemetryReading", reading.Id, $"Telemetry recorded for sensor {sensor.Id}");
        await db.SaveChangesAsync(cancellationToken);
        return reading;
    }

    public async Task<DeviceStateEvent> RecordDeviceStateAsync(
        DeviceStateEvent stateEvent,
        CancellationToken cancellationToken)
    {
        var device = await db.Devices.FirstOrDefaultAsync(x => x.Id == stateEvent.DeviceId, cancellationToken)
            ?? throw new BusinessRuleException("The selected device does not exist.");
        var state = NormalizeState(stateEvent.State);
        stateEvent.EventType = RequiredText(stateEvent.EventType, "Event type", 100);
        if (stateEvent.OccurredAt == default || stateEvent.OccurredAt > DateTime.UtcNow.AddMinutes(5))
            throw new BusinessRuleException("A valid device event time is required.");
        if (await db.DeviceStateEvents.AnyAsync(x =>
                x.DeviceId == stateEvent.DeviceId &&
                x.EventType == stateEvent.EventType &&
                x.OccurredAt == stateEvent.OccurredAt,
                cancellationToken))
            throw new BusinessRuleException("This device state event has already been recorded.");

        stateEvent.Id = Guid.NewGuid();
        stateEvent.State = state;
        stateEvent.ReceivedAt = DateTime.UtcNow;
        db.DeviceStateEvents.Add(stateEvent);
        device.ConnectionStatus = state;
        if (!device.LastSeenAt.HasValue || stateEvent.OccurredAt > device.LastSeenAt.Value)
            device.LastSeenAt = stateEvent.OccurredAt;

        if (state == "Offline")
        {
            var activeAlert = await db.TechnicalAlerts.AnyAsync(x =>
                x.DeviceId == device.Id &&
                x.Type == "DeviceOffline" &&
                (x.Status == "New" || x.Status == "Acknowledged"), cancellationToken);
            if (!activeAlert)
            {
                db.TechnicalAlerts.Add(new TechnicalAlert
                {
                    Id = Guid.NewGuid(),
                    RoomId = device.RoomId,
                    DeviceId = device.Id,
                    Type = "DeviceOffline",
                    Description = $"Device {device.ExternalId} reported an offline state.",
                    OccurredAt = stateEvent.OccurredAt,
                    Status = "New"
                });
            }
        }
        else if (state == "Online")
        {
            var openAlerts = await db.TechnicalAlerts
                .Where(x => x.DeviceId == device.Id && x.Type == "DeviceOffline" &&
                    (x.Status == "New" || x.Status == "Acknowledged"))
                .ToListAsync(cancellationToken);
            foreach (var alert in openAlerts)
                alert.Status = "Resolved";
        }

        AddAudit("Record", "DeviceStateEvent", stateEvent.Id, $"Device {device.Id} state changed to {state}");
        await db.SaveChangesAsync(cancellationToken);
        return stateEvent;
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

    private static string NormalizeState(string? state)
    {
        var match = new[] { "Online", "Offline", "Maintenance", "Unknown" }
            .FirstOrDefault(x => x.Equals(state?.Trim(), StringComparison.OrdinalIgnoreCase));
        return match ?? throw new BusinessRuleException("Invalid device state. Allowed values: Online, Offline, Maintenance, Unknown.");
    }

    private static string RequiredText(string? value, string name, int maximumLength)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (normalized.Length is 0 || normalized.Length > maximumLength)
            throw new BusinessRuleException($"{name} is required and must not exceed {maximumLength} characters.");
        return normalized;
    }
}

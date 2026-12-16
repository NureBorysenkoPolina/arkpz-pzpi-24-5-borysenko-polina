using Clinic.Api.Data.Entities;

namespace Clinic.Api.Interfaces;

public interface IDeviceMonitoringService
{
    Task<TelemetryReading> RecordTelemetryAsync(TelemetryReading reading, CancellationToken cancellationToken);
    Task<DeviceStateEvent> RecordDeviceStateAsync(DeviceStateEvent stateEvent, CancellationToken cancellationToken);
}

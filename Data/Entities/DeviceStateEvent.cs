namespace Clinic.Api.Data.Entities;

public sealed class DeviceStateEvent : IEntity
{
    public Guid Id { get; set; }
    public Guid DeviceId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
    public DateTime ReceivedAt { get; set; }
    public string State { get; set; } = string.Empty;
}

namespace Clinic.Api.Data.Entities;

public sealed class TechnicalAlert : IEntity
{
    public Guid Id { get; set; }
    public Guid RoomId { get; set; }
    public Guid? DeviceId { get; set; }
    public Guid? SensorId { get; set; }
    public Guid? ReadingId { get; set; }
    public Guid? MaintenanceTaskId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
    public string Status { get; set; } = "New";
}

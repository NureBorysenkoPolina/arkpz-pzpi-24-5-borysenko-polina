namespace Clinic.Api.Data.Entities;

public sealed class TelemetryReading : IEntity
{
    public Guid Id { get; set; }
    public Guid SensorId { get; set; }
    public DateTime MeasuredAt { get; set; }
    public DateTime ReceivedAt { get; set; }
    public decimal Value { get; set; }
    public string Unit { get; set; } = string.Empty;
}

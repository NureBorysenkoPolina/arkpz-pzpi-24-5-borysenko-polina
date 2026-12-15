namespace Clinic.Api.Data.Entities;

public sealed class MonitoringRule : IEntity
{
    public Guid Id { get; set; }
    public Guid RoomId { get; set; }
    public Guid? SensorId { get; set; }
    public string Metric { get; set; } = string.Empty;
    public decimal? MinValue { get; set; }
    public decimal? MaxValue { get; set; }
    public bool IsActive { get; set; } = true;
}

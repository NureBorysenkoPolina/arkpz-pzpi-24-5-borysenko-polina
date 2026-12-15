namespace Clinic.Api.Data.Entities;

public sealed class RoomUtilizationAggregate : IEntity
{
    public Guid Id { get; set; }
    public Guid RoomId { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public int OccupiedMinutes { get; set; }
    public int DowntimeMinutes { get; set; }
    public string CalculationSource { get; set; } = string.Empty;
    public DateTime CalculatedAt { get; set; }
}

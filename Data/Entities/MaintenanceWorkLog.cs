namespace Clinic.Api.Data.Entities;

public sealed class MaintenanceWorkLog : IEntity
{
    public Guid Id { get; set; }
    public Guid MaintenanceTaskId { get; set; }
    public Guid PerformerUserId { get; set; }
    public DateTime PerformedAt { get; set; }
    public string Description { get; set; } = string.Empty;
}

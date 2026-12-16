namespace Clinic.Api.Data.Entities;

public sealed class MaintenanceTask : IEntity
{
    public Guid Id { get; set; }
    public Guid RoomId { get; set; }
    public Guid? AssigneeUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = "Medium";
    public string Status { get; set; } = "Open";
    public DateTime? DueAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public string? CompletionSummary { get; set; }
}

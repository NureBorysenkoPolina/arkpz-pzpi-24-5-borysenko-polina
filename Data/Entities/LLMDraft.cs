namespace Clinic.Api.Data.Entities;

public sealed class LLMDraft : IEntity
{
    public Guid Id { get; set; }
    public Guid RequestedByUserId { get; set; }
    public Guid? AppointmentId { get; set; }
    public Guid? MaintenanceTaskId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft";
    public DateTime CreatedAt { get; set; }
}

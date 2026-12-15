namespace Clinic.Api.Data.Entities;

public sealed class AuditLog : IEntity
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public string Source { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public DateTime OccurredAt { get; set; }
    public string? ChangeSummary { get; set; }
}

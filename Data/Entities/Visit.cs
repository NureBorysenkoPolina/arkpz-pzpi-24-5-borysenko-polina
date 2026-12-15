namespace Clinic.Api.Data.Entities;

public sealed class Visit : IEntity
{
    public Guid Id { get; set; }
    public Guid AppointmentId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? OccurredAt { get; set; }
    public string? Summary { get; set; }
}

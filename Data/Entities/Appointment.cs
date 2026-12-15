namespace Clinic.Api.Data.Entities;

public sealed class Appointment : IEntity
{
    public Guid Id { get; set; }
    public Guid ClientId { get; set; }
    public Guid SpecialistId { get; set; }
    public Guid ServiceId { get; set; }
    public Guid RoomId { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public string Status { get; set; } = "Scheduled";
    public string? Notes { get; set; }
}

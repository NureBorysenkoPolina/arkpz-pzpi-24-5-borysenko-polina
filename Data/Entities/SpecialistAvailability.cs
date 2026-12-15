namespace Clinic.Api.Data.Entities;

public sealed class SpecialistAvailability : IEntity
{
    public Guid Id { get; set; }
    public Guid SpecialistId { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public string Type { get; set; } = string.Empty;
}

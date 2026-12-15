namespace Clinic.Api.Data.Entities;

public sealed class Room : IEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string ReadinessStatus { get; set; } = "Unknown";
}

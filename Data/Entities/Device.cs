namespace Clinic.Api.Data.Entities;

public sealed class Device : IEntity
{
    public Guid Id { get; set; }
    public Guid RoomId { get; set; }
    public string ExternalId { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string ConnectionStatus { get; set; } = "Unknown";
    public DateTime? LastSeenAt { get; set; }
}

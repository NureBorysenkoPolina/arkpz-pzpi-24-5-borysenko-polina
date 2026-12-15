namespace Clinic.Api.Data.Entities;

public sealed class Sensor : IEntity
{
    public Guid Id { get; set; }
    public Guid DeviceId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
}

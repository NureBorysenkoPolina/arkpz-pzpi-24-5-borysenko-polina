namespace Clinic.Api.Data.Entities;

public sealed class ClinicService : IEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsApproved { get; set; }
    public bool IsActive { get; set; } = true;
}

namespace Clinic.Api.Data.Entities;

public sealed class Role : IEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

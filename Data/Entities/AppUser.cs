using System.Text.Json.Serialization;

namespace Clinic.Api.Data.Entities;

public sealed class AppUser : IEntity
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    [JsonIgnore]
    public string PasswordHash { get; set; } = string.Empty;
}

using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.HasIndex(entity => entity.Name).IsUnique();
        builder.Property(entity => entity.Name).HasMaxLength(100);
        builder.HasData(
            new Role { Id = Guid.Parse("10000000-0000-0000-0000-000000000001"), Name = "Admin", Description = "Full system administration" },
            new Role { Id = Guid.Parse("10000000-0000-0000-0000-000000000002"), Name = "Receptionist", Description = "Client and appointment management" },
            new Role { Id = Guid.Parse("10000000-0000-0000-0000-000000000003"), Name = "Specialist", Description = "Specialist clinical workflows" },
            new Role { Id = Guid.Parse("10000000-0000-0000-0000-000000000004"), Name = "Technician", Description = "Equipment and maintenance workflows" });
    }
}

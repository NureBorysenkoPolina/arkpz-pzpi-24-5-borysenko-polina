using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.HasKey(entity => new { entity.UserId, entity.RoleId });
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(entity => entity.UserId);
        builder.HasOne<Role>()
            .WithMany()
            .HasForeignKey(entity => entity.RoleId);
    }
}

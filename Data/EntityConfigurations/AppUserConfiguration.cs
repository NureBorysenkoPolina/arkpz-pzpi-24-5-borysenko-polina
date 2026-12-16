using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.HasIndex(entity => entity.Email).IsUnique();
        builder.Property(entity => entity.Email).HasMaxLength(320);
        builder.Property(entity => entity.DisplayName).HasMaxLength(200);
        builder.Property(entity => entity.PasswordHash).HasMaxLength(500).IsRequired();
    }
}

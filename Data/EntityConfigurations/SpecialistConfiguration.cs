using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class SpecialistConfiguration : IEntityTypeConfiguration<Specialist>
{
    public void Configure(EntityTypeBuilder<Specialist> builder)
    {
        builder.HasIndex(entity => entity.UserId).IsUnique();
        builder.Property(entity => entity.DisplayName).HasMaxLength(200);
        builder.Property(entity => entity.Specialization).HasMaxLength(150);
        builder.HasOne<AppUser>()
            .WithOne()
            .HasForeignKey<Specialist>(entity => entity.UserId);
    }
}

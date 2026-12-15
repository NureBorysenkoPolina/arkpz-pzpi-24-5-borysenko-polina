using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class SpecialistAvailabilityConfiguration : IEntityTypeConfiguration<SpecialistAvailability>
{
    public void Configure(EntityTypeBuilder<SpecialistAvailability> builder)
    {
        builder.HasOne<Specialist>()
            .WithMany()
            .HasForeignKey(entity => entity.SpecialistId);
    }
}

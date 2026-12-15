using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class VisitConfiguration : IEntityTypeConfiguration<Visit>
{
    public void Configure(EntityTypeBuilder<Visit> builder)
    {
        builder.HasIndex(entity => entity.AppointmentId).IsUnique();
        builder.HasOne<Appointment>()
            .WithOne()
            .HasForeignKey<Visit>(entity => entity.AppointmentId);
    }
}

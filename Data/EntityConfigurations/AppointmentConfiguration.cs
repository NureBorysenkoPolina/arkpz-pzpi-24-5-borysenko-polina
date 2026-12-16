using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.HasIndex(entity => new { entity.SpecialistId, entity.StartsAt, entity.EndsAt });
        builder.HasIndex(entity => new { entity.RoomId, entity.StartsAt, entity.EndsAt });
        builder.HasOne<Client>()
            .WithMany()
            .HasForeignKey(entity => entity.ClientId);
        builder.HasOne<Specialist>()
            .WithMany()
            .HasForeignKey(entity => entity.SpecialistId);
        builder.HasOne<ClinicService>()
            .WithMany()
            .HasForeignKey(entity => entity.ServiceId);
        builder.HasOne<Room>()
            .WithMany()
            .HasForeignKey(entity => entity.RoomId);
    }
}

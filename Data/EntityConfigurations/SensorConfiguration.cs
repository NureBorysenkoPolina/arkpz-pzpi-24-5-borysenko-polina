using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class SensorConfiguration : IEntityTypeConfiguration<Sensor>
{
    public void Configure(EntityTypeBuilder<Sensor> builder)
    {
        builder.Property(entity => entity.Unit).HasMaxLength(20);
        builder.HasOne<Device>()
            .WithMany()
            .HasForeignKey(entity => entity.DeviceId);
    }
}

using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class TelemetryReadingConfiguration : IEntityTypeConfiguration<TelemetryReading>
{
    public void Configure(EntityTypeBuilder<TelemetryReading> builder)
    {
        builder.HasIndex(entity => new { entity.SensorId, entity.MeasuredAt }).IsUnique();
        builder.Property(entity => entity.Value).HasPrecision(18, 6);
        builder.Property(entity => entity.Unit).HasMaxLength(20);
        builder.HasOne<Sensor>()
            .WithMany()
            .HasForeignKey(entity => entity.SensorId);
    }
}

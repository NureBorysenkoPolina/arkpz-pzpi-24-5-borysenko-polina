using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class TechnicalAlertConfiguration : IEntityTypeConfiguration<TechnicalAlert>
{
    public void Configure(EntityTypeBuilder<TechnicalAlert> builder)
    {
        builder.HasOne<Room>()
            .WithMany()
            .HasForeignKey(entity => entity.RoomId);
        builder.HasOne<Device>()
            .WithMany()
            .HasForeignKey(entity => entity.DeviceId);
        builder.HasOne<Sensor>()
            .WithMany()
            .HasForeignKey(entity => entity.SensorId);
        builder.HasOne<TelemetryReading>()
            .WithMany()
            .HasForeignKey(entity => entity.ReadingId);
        builder.HasOne<MaintenanceTask>()
            .WithMany()
            .HasForeignKey(entity => entity.MaintenanceTaskId);
    }
}

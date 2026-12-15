using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class MonitoringRuleConfiguration : IEntityTypeConfiguration<MonitoringRule>
{
    public void Configure(EntityTypeBuilder<MonitoringRule> builder)
    {
        builder.Property(entity => entity.MinValue).HasPrecision(18, 6);
        builder.Property(entity => entity.MaxValue).HasPrecision(18, 6);
        builder.HasOne<Room>()
            .WithMany()
            .HasForeignKey(entity => entity.RoomId);
        builder.HasOne<Sensor>()
            .WithMany()
            .HasForeignKey(entity => entity.SensorId);
    }
}

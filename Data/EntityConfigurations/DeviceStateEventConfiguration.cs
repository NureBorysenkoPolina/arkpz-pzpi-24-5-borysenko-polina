using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class DeviceStateEventConfiguration : IEntityTypeConfiguration<DeviceStateEvent>
{
    public void Configure(EntityTypeBuilder<DeviceStateEvent> builder)
    {
        builder.HasIndex(entity => new { entity.DeviceId, entity.EventType, entity.OccurredAt })
            .IsUnique();
        builder.Property(entity => entity.State).HasMaxLength(100);
        builder.HasOne<Device>()
            .WithMany()
            .HasForeignKey(entity => entity.DeviceId);
    }
}

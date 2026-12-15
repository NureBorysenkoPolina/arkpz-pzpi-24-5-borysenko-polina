using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.HasIndex(entity => entity.ExternalId).IsUnique();
        builder.Property(entity => entity.ExternalId).HasMaxLength(100);
        builder.Property(entity => entity.Type).HasMaxLength(100);
        builder.HasOne<Room>()
            .WithMany()
            .HasForeignKey(entity => entity.RoomId);
    }
}

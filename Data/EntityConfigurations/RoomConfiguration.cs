using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.HasIndex(entity => entity.Name).IsUnique();
        builder.Property(entity => entity.Name).HasMaxLength(100);
        builder.Property(entity => entity.Location).HasMaxLength(200);
    }
}

using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class MaintenanceTaskConfiguration : IEntityTypeConfiguration<MaintenanceTask>
{
    public void Configure(EntityTypeBuilder<MaintenanceTask> builder)
    {
        builder.Property(entity => entity.Title).HasMaxLength(200);
        builder.HasOne<Room>()
            .WithMany()
            .HasForeignKey(entity => entity.RoomId);
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(entity => entity.AssigneeUserId);
    }
}

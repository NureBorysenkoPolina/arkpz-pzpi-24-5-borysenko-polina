using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class MaintenanceWorkLogConfiguration : IEntityTypeConfiguration<MaintenanceWorkLog>
{
    public void Configure(EntityTypeBuilder<MaintenanceWorkLog> builder)
    {
        builder.HasOne<MaintenanceTask>()
            .WithMany()
            .HasForeignKey(entity => entity.MaintenanceTaskId);
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(entity => entity.PerformerUserId);
    }
}

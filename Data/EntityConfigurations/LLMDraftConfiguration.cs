using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Api.Data.EntityConfigurations;

public sealed class LLMDraftConfiguration : IEntityTypeConfiguration<LLMDraft>
{
    public void Configure(EntityTypeBuilder<LLMDraft> builder)
    {
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(entity => entity.RequestedByUserId);
        builder.HasOne<Appointment>()
            .WithMany()
            .HasForeignKey(entity => entity.AppointmentId);
        builder.HasOne<MaintenanceTask>()
            .WithMany()
            .HasForeignKey(entity => entity.MaintenanceTaskId);
    }
}

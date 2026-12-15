using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Api.Data;

public sealed class ClinicDbContext(DbContextOptions<ClinicDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Specialist> Specialists => Set<Specialist>();
    public DbSet<ClinicService> Services => Set<ClinicService>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Visit> Visits => Set<Visit>();
    public DbSet<SpecialistAvailability> SpecialistAvailabilities => Set<SpecialistAvailability>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<Sensor> Sensors => Set<Sensor>();
    public DbSet<TelemetryReading> TelemetryReadings => Set<TelemetryReading>();
    public DbSet<DeviceStateEvent> DeviceStateEvents => Set<DeviceStateEvent>();
    public DbSet<MonitoringRule> MonitoringRules => Set<MonitoringRule>();
    public DbSet<MaintenanceTask> MaintenanceTasks => Set<MaintenanceTask>();
    public DbSet<TechnicalAlert> TechnicalAlerts => Set<TechnicalAlert>();
    public DbSet<MaintenanceWorkLog> MaintenanceWorkLogs => Set<MaintenanceWorkLog>();
    public DbSet<RoomUtilizationAggregate> RoomUtilizationAggregates => Set<RoomUtilizationAggregate>();
    public DbSet<LLMDraft> LLMDrafts => Set<LLMDraft>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClinicDbContext).Assembly);
    }
}

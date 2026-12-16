using Clinic.Api.Data.Entities;

namespace Clinic.Api.Interfaces;

public interface IMaintenanceWorkflowService
{
    Task<bool> AssignAsync(Guid taskId, Guid assigneeId, Guid actorId, CancellationToken cancellationToken);
    Task<bool> StartAsync(Guid taskId, Guid actorId, bool isAdmin, CancellationToken cancellationToken);
    Task<bool> BlockAsync(Guid taskId, string reason, Guid actorId, bool isAdmin, CancellationToken cancellationToken);
    Task<bool> CompleteAsync(Guid taskId, string summary, Guid actorId, bool isAdmin, CancellationToken cancellationToken);
    Task<MaintenanceWorkLog?> AddWorkLogAsync(Guid taskId, string description, DateTime? performedAt, Guid actorId, CancellationToken cancellationToken);
    Task<MaintenanceTask?> CreateFromAlertAsync(Guid alertId, Guid actorId, CancellationToken cancellationToken);
}

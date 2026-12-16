using Clinic.Api.Data.Entities;

namespace Clinic.Api.Interfaces;

public interface ITechnicalAlertService
{
    Task<IReadOnlyList<TechnicalAlert>> GetAllAsync(CancellationToken cancellationToken);
    Task<TechnicalAlert?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> AcknowledgeAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> ResolveAsync(Guid id, CancellationToken cancellationToken);
}

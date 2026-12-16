using Clinic.Api.Data.Entities;

namespace Clinic.Api.Interfaces;

public interface IVisitService
{
    Task<IReadOnlyList<Visit>> GetAllAsync(CancellationToken cancellationToken);
    Task<Visit?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Visit> CreateAsync(Visit visit, CancellationToken cancellationToken);
    Task<bool> UpdateAsync(Guid id, Visit visit, CancellationToken cancellationToken);
    Task<bool> CompleteAsync(Guid id, string? summary, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}

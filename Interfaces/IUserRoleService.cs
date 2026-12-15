using Clinic.Api.Data.Entities;

namespace Clinic.Api.Interfaces;

public interface IUserRoleService
{
    Task<IReadOnlyList<UserRole>> GetAllAsync(CancellationToken cancellationToken);
    Task<UserRole?> GetByIdAsync(Guid userId, Guid roleId, CancellationToken cancellationToken);
    Task<UserRole> CreateAsync(UserRole link, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid userId, Guid roleId, CancellationToken cancellationToken);
}

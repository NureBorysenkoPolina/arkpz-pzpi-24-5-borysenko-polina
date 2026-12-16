using Clinic.Api.Auth;
using Clinic.Api.Data.Entities;

namespace Clinic.Api.Interfaces;

public interface IAdministrationService
{
    Task<IReadOnlyList<AdminUserResponse>> GetUsersAsync(CancellationToken cancellationToken);
    Task<AdminUserResponse?> GetUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<AdminUserResponse> CreateUserAsync(CreateUserRequest request, Guid actorId, CancellationToken cancellationToken);
    Task<bool> SetUserActiveAsync(Guid userId, bool isActive, Guid actorId, CancellationToken cancellationToken);
    Task<bool> ResetPasswordAsync(Guid userId, string password, Guid actorId, CancellationToken cancellationToken);
    Task<AdminDashboardResponse> GetDashboardAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<AuditLog>> GetAuditLogsAsync(int limit, CancellationToken cancellationToken);
}

namespace Clinic.Api.Auth;

public sealed record LoginRequest(string Email, string Password);

public sealed record AuthenticatedUser(Guid Id, string Email, string DisplayName, IReadOnlyList<string> Roles);

public sealed record LoginResponse(string AccessToken, DateTime ExpiresAt, AuthenticatedUser User);

public sealed record CreateUserRequest(string Email, string DisplayName, string Password, IReadOnlyList<string> Roles);

public sealed record AdminUserResponse(Guid Id, string Email, string DisplayName, bool IsActive, IReadOnlyList<string> Roles);

public sealed record AdminDashboardResponse(
    int TotalUsers,
    int ActiveUsers,
    int TotalClients,
    int ActiveSpecialists,
    int AppointmentsToday,
    int OpenMaintenanceTasks,
    int NewTechnicalAlerts);

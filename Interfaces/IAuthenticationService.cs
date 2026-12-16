using Clinic.Api.Auth;

namespace Clinic.Api.Interfaces;

public interface IAuthenticationService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
}

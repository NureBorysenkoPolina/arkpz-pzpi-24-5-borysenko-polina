using Clinic.Api.Auth;
using Clinic.Api.Data;
using Clinic.Api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Api.Services;

public sealed class AuthenticationService(ClinicDbContext db, JwtTokenService tokenService) : IAuthenticationService
{
    public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
            return null;

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Email == email, cancellationToken);

        if (user is null || !user.IsActive || !PasswordHashService.Verify(request.Password, user.PasswordHash))
            return null;

        var roles = await (from link in db.UserRoles
                           join role in db.Roles on link.RoleId equals role.Id
                           where link.UserId == user.Id
                           select role.Name).ToListAsync(cancellationToken);

        var (token, expiresAt) = tokenService.CreateToken(user, roles);
        return new LoginResponse(token, expiresAt,
            new AuthenticatedUser(user.Id, user.Email, user.DisplayName, roles));
    }
}

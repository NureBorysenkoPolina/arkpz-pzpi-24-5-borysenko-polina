using Clinic.Api.Auth;
using Clinic.Api.Data;
using Clinic.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Api.Services;

public static class AdminBootstrapper
{
    public static async Task SeedConfiguredAdministratorAsync(IServiceProvider services, IConfiguration configuration)
    {
        var emailValue = configuration["Bootstrap:AdminEmail"];
        var password = configuration["Bootstrap:AdminPassword"];
        if (string.IsNullOrWhiteSpace(emailValue) && string.IsNullOrWhiteSpace(password))
            return;

        if (string.IsNullOrWhiteSpace(emailValue) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Both Bootstrap:AdminEmail and Bootstrap:AdminPassword must be configured together.");

        var email = AdministrationService.NormalizeEmail(emailValue);
        AdministrationService.ValidatePassword(password);

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        await db.Database.MigrateAsync();

        var adminRole = await db.Roles.FirstOrDefaultAsync(x => x.Name == "Admin")
            ?? throw new InvalidOperationException("The Admin role is missing. Apply database migrations before bootstrapping.");

        var user = await db.Users.FirstOrDefaultAsync(x => x.Email == email);
        if (user is null)
        {
            user = new AppUser
            {
                Id = Guid.NewGuid(),
                Email = email,
                DisplayName = configuration["Bootstrap:AdminDisplayName"]?.Trim() is { Length: > 0 } displayName
                    ? displayName
                    : "Clinic Administrator",
                PasswordHash = PasswordHashService.Hash(password),
                IsActive = true
            };
            db.Users.Add(user);
        }
        else if (!user.IsActive)
        {
            throw new InvalidOperationException("The configured bootstrap administrator account is inactive.");
        }
        else if (string.IsNullOrEmpty(user.PasswordHash))
        {
            user.PasswordHash = PasswordHashService.Hash(password);
        }

        if (!await db.UserRoles.AnyAsync(x => x.UserId == user.Id && x.RoleId == adminRole.Id))
            db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = adminRole.Id });

        await db.SaveChangesAsync();
    }
}

using System.Net.Mail;
using System.Data;
using Clinic.Api.Auth;
using Clinic.Api.Data;
using Clinic.Api.Data.Entities;
using Clinic.Api.Exceptions;
using Clinic.Api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Api.Services;

public sealed class AdministrationService(ClinicDbContext db) : IAdministrationService
{
    public async Task<IReadOnlyList<AdminUserResponse>> GetUsersAsync(CancellationToken cancellationToken)
    {
        var users = await db.Users.AsNoTracking().OrderBy(x => x.Email).ToListAsync(cancellationToken);
        var roleLinks = await (from link in db.UserRoles.AsNoTracking()
                               join role in db.Roles.AsNoTracking() on link.RoleId equals role.Id
                               select new { link.UserId, role.Name }).ToListAsync(cancellationToken);

        return users.Select(user => ToResponse(user, roleLinks
            .Where(x => x.UserId == user.Id)
            .Select(x => x.Name)
            .ToArray())).ToArray();
    }

    public async Task<AdminUserResponse?> GetUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == userId, cancellationToken);
        if (user is null)
            return null;

        var roles = await (from link in db.UserRoles.AsNoTracking()
                           join role in db.Roles.AsNoTracking() on link.RoleId equals role.Id
                           where link.UserId == userId
                           select role.Name).ToArrayAsync(cancellationToken);
        return ToResponse(user, roles);
    }

    public async Task<AdminUserResponse> CreateUserAsync(CreateUserRequest request, Guid actorId, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        var password = request.Password ?? string.Empty;
        ValidatePassword(password);
        var displayName = request.DisplayName?.Trim() ?? string.Empty;
        if (displayName.Length is < 2 or > 200)
            throw new BusinessRuleException("Display name must contain between 2 and 200 characters.");

        if (await db.Users.AnyAsync(x => x.Email == email, cancellationToken))
            throw new BusinessRuleException("A user with this email already exists.");

        var requestedRoles = (request.Roles ?? [])
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (requestedRoles.Length == 0)
            throw new BusinessRuleException("At least one role must be assigned.");

        var roles = await db.Roles
            .Where(x => requestedRoles.Contains(x.Name))
            .ToListAsync(cancellationToken);
        if (roles.Count != requestedRoles.Length)
            throw new BusinessRuleException("One or more requested roles do not exist.");

        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            Email = email,
            DisplayName = displayName,
            PasswordHash = PasswordHashService.Hash(password),
            IsActive = true
        };
        db.Users.Add(user);
        foreach (var role in roles)
            db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id });

        AddAudit(actorId, "Create", "AppUser", user.Id, $"Created account {email}");
        await db.SaveChangesAsync(cancellationToken);

        return ToResponse(user, roles.Select(x => x.Name).ToArray());
    }

    public async Task<bool> SetUserActiveAsync(Guid userId, bool isActive, Guid actorId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var user = await db.Users.FirstOrDefaultAsync(x => x.Id == userId, cancellationToken);
        if (user is null)
            return false;

        if (!isActive && user.IsActive && await IsLastActiveAdminAsync(userId, cancellationToken))
            throw new BusinessRuleException("The last active administrator cannot be deactivated.");

        if (user.IsActive == isActive)
        {
            await transaction.CommitAsync(cancellationToken);
            return true;
        }

        user.IsActive = isActive;
        AddAudit(actorId, isActive ? "Activate" : "Deactivate", "AppUser", userId, $"Account {user.Email} {(isActive ? "activated" : "deactivated")}");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ResetPasswordAsync(Guid userId, string password, Guid actorId, CancellationToken cancellationToken)
    {
        ValidatePassword(password);
        var user = await db.Users.FirstOrDefaultAsync(x => x.Id == userId, cancellationToken);
        if (user is null)
            return false;

        user.PasswordHash = PasswordHashService.Hash(password);
        AddAudit(actorId, "ResetPassword", "AppUser", userId, $"Password reset for {user.Email}");
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<AdminDashboardResponse> GetDashboardAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var dayStart = now.Date;
        var dayEnd = dayStart.AddDays(1);
        var userCounts = await db.Users.AsNoTracking().GroupBy(_ => 1)
            .Select(group => new { Total = group.Count(), Active = group.Count(x => x.IsActive) })
            .FirstOrDefaultAsync(cancellationToken);

        return new AdminDashboardResponse(
            userCounts?.Total ?? 0,
            userCounts?.Active ?? 0,
            await db.Clients.CountAsync(cancellationToken),
            await db.Specialists.CountAsync(x => x.IsActive, cancellationToken),
            await db.Appointments.CountAsync(x => x.StartsAt >= dayStart && x.StartsAt < dayEnd, cancellationToken),
            await db.MaintenanceTasks.CountAsync(x => x.Status != "Closed" && x.Status != "Cancelled", cancellationToken),
            await db.TechnicalAlerts.CountAsync(x => x.Status == "New", cancellationToken));
    }

    public async Task<IReadOnlyList<AuditLog>> GetAuditLogsAsync(int limit, CancellationToken cancellationToken)
    {
        if (limit is < 1 or > 500)
            throw new BusinessRuleException("Audit log limit must be between 1 and 500.");

        return await db.AuditLogs.AsNoTracking()
            .OrderByDescending(x => x.OccurredAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public static void ValidatePassword(string? password)
    {
        if (string.IsNullOrEmpty(password) ||
            password.Length < 12 || password.Length > 256 ||
            !password.Any(char.IsUpper) ||
            !password.Any(char.IsLower) ||
            !password.Any(char.IsDigit))
        {
            throw new BusinessRuleException("Password must be 12-256 characters and include uppercase, lowercase, and numeric characters.");
        }
    }

    public static string NormalizeEmail(string? email)
    {
        var normalized = email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (normalized.Length == 0)
            throw new BusinessRuleException("A valid email address is required.");
        try
        {
            if (normalized.Length > 320 || !new MailAddress(normalized).Address.Equals(normalized, StringComparison.OrdinalIgnoreCase))
                throw new BusinessRuleException("A valid email address is required.");
        }
        catch (FormatException)
        {
            throw new BusinessRuleException("A valid email address is required.");
        }

        return normalized;
    }

    private async Task<bool> IsLastActiveAdminAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await db.UserRoles
            .Where(link => link.UserId == userId)
            .Join(db.Roles, link => link.RoleId, role => role.Id, (link, role) => role.Name)
            .AnyAsync(name => name == "Admin", cancellationToken)
            && await db.Users
                .Where(user => user.Id != userId && user.IsActive)
                .Join(db.UserRoles, user => user.Id, link => link.UserId, (user, link) => link)
                .Join(db.Roles, link => link.RoleId, role => role.Id, (_, role) => role.Name)
                .AnyAsync(name => name == "Admin", cancellationToken) == false;
    }

    private void AddAudit(Guid actorId, string action, string entityType, Guid entityId, string summary) =>
        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = actorId,
            Source = "Clinic.Api",
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            OccurredAt = DateTime.UtcNow,
            ChangeSummary = summary
        });

    private static AdminUserResponse ToResponse(AppUser user, IReadOnlyList<string> roles) =>
        new(user.Id, user.Email, user.DisplayName, user.IsActive, roles);
}

using Clinic.Api.Data;
using Clinic.Api.Data.Entities;
using Clinic.Api.Exceptions;
using Clinic.Api.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Security.Claims;

namespace Clinic.Api.Services;

public sealed class UserRoleService(ClinicDbContext db, IHttpContextAccessor httpContextAccessor) : IUserRoleService
{
    public async Task<IReadOnlyList<UserRole>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await db.UserRoles.AsNoTracking().ToListAsync(cancellationToken);
    }

    public async Task<UserRole?> GetByIdAsync(Guid userId, Guid roleId, CancellationToken cancellationToken)
    {
        return await db.UserRoles.FindAsync([userId, roleId], cancellationToken);
    }

    public async Task<UserRole> CreateAsync(UserRole link, CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstOrDefaultAsync(x => x.Id == link.UserId, cancellationToken)
            ?? throw new BusinessRuleException("The selected user does not exist.");
        if (!user.IsActive)
            throw new BusinessRuleException("The selected user is inactive.");

        if (!await db.Roles.AnyAsync(x => x.Id == link.RoleId, cancellationToken))
            throw new BusinessRuleException("The selected role does not exist.");

        if (await db.UserRoles.AnyAsync(x => x.UserId == link.UserId && x.RoleId == link.RoleId, cancellationToken))
            throw new BusinessRuleException("The user already has this role.");

        db.UserRoles.Add(link);
        AddAudit("Assign", link.UserId, $"Role {link.RoleId} assigned to user");
        await db.SaveChangesAsync(cancellationToken);

        return link;
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid roleId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var link = await db.UserRoles.FindAsync([userId, roleId], cancellationToken);

        if (link is null)
        {
            return false;
        }

        var roleName = await db.Roles.Where(x => x.Id == roleId).Select(x => x.Name).FirstOrDefaultAsync(cancellationToken);
        if (roleName == "Admin" &&
            await db.Users.Where(x => x.Id == userId && x.IsActive).AnyAsync(cancellationToken) &&
            !await HasOtherActiveAdminAsync(userId, cancellationToken))
            throw new BusinessRuleException("The last active administrator role cannot be removed.");

        db.UserRoles.Remove(link);
        AddAudit("Revoke", userId, $"Role {roleId} revoked from user");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    private Task<bool> HasOtherActiveAdminAsync(Guid excludedUserId, CancellationToken cancellationToken) =>
        (from user in db.Users
         join link in db.UserRoles on user.Id equals link.UserId
         join role in db.Roles on link.RoleId equals role.Id
         where user.Id != excludedUserId && user.IsActive && role.Name == "Admin"
         select user.Id).AnyAsync(cancellationToken);

    private void AddAudit(string action, Guid userId, string summary)
    {
        var principal = httpContextAccessor.HttpContext?.User;
        var actorId = Guid.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : (Guid?)null;

        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = actorId,
            Source = "Clinic.Api",
            Action = action,
            EntityType = "UserRole",
            EntityId = userId,
            OccurredAt = DateTime.UtcNow,
            ChangeSummary = summary
        });
    }
}

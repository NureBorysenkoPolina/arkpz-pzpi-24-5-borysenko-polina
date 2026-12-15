using Clinic.Api.Data;
using Clinic.Api.Data.Entities;
using Clinic.Api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Api.Services;

public sealed class UserRoleService(ClinicDbContext db) : IUserRoleService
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
        db.UserRoles.Add(link);
        await db.SaveChangesAsync(cancellationToken);

        return link;
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid roleId, CancellationToken cancellationToken)
    {
        var link = await db.UserRoles.FindAsync([userId, roleId], cancellationToken);

        if (link is null)
        {
            return false;
        }

        db.UserRoles.Remove(link);
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }
}

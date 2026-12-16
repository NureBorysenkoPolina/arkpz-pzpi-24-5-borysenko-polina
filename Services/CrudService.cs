using Clinic.Api.Data;
using Clinic.Api.Data.Entities;
using Clinic.Api.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Clinic.Api.Services;

public sealed class CrudService<TEntity>(
    ClinicDbContext db,
    EntityBusinessRules businessRules,
    IHttpContextAccessor httpContextAccessor) : ICrudService<TEntity>
    where TEntity : class, IEntity
{
    public async Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken) =>
        await db.Set<TEntity>().AsNoTracking().ToListAsync(cancellationToken);

    public async Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Set<TEntity>().FindAsync([id], cancellationToken);

    public async Task<TEntity> CreateAsync(TEntity entity, CancellationToken cancellationToken)
    {
        await businessRules.ValidateForWriteAsync(entity, null, cancellationToken);
        entity.Id = Guid.NewGuid();
        db.Set<TEntity>().Add(entity);
        AddAudit("Create", entity.Id, $"Created {typeof(TEntity).Name}");
        await db.SaveChangesAsync(cancellationToken);

        return entity;
    }

    public async Task<bool> UpdateAsync(Guid id, TEntity entity, CancellationToken cancellationToken)
    {
        var existing = await db.Set<TEntity>().FindAsync([id], cancellationToken);

        if (existing is null)
        {
            return false;
        }

        await businessRules.ValidateForWriteAsync(entity, id, cancellationToken);
        entity.Id = id;
        db.Entry(existing).CurrentValues.SetValues(entity);
        AddAudit("Update", id, $"Updated {typeof(TEntity).Name}");
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await db.Set<TEntity>().FindAsync([id], cancellationToken);

        if (entity is null)
        {
            return false;
        }

        await businessRules.ValidateForDeleteAsync(entity, cancellationToken);
        db.Set<TEntity>().Remove(entity);
        AddAudit("Delete", id, $"Deleted {typeof(TEntity).Name}");
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    private void AddAudit(string action, Guid entityId, string summary)
    {
        var principal = httpContextAccessor.HttpContext?.User;
        var userId = Guid.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : (Guid?)null;

        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Source = "Clinic.Api",
            Action = action,
            EntityType = typeof(TEntity).Name,
            EntityId = entityId,
            OccurredAt = DateTime.UtcNow,
            ChangeSummary = summary
        });
    }
}

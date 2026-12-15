using Clinic.Api.Data;
using Clinic.Api.Data.Entities;
using Clinic.Api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Api.Services;

public sealed class CrudService<TEntity>(ClinicDbContext db) : ICrudService<TEntity>
    where TEntity : class, IEntity
{
    public async Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken) =>
        await db.Set<TEntity>().AsNoTracking().ToListAsync(cancellationToken);

    public async Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Set<TEntity>().FindAsync([id], cancellationToken);

    public async Task<TEntity> CreateAsync(TEntity entity, CancellationToken cancellationToken)
    {
        db.Set<TEntity>().Add(entity);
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

        entity.Id = id;
        db.Entry(existing).CurrentValues.SetValues(entity);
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

        db.Set<TEntity>().Remove(entity);
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }
}

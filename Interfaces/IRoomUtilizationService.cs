using Clinic.Api.Data.Entities;

namespace Clinic.Api.Interfaces;

public interface IRoomUtilizationService
{
    Task<IReadOnlyList<RoomUtilizationAggregate>> GetAllAsync(CancellationToken cancellationToken);
    Task<RoomUtilizationAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<RoomUtilizationAggregate> CalculateAsync(Guid roomId, DateTime periodStart, DateTime periodEnd, Guid actorId, CancellationToken cancellationToken);
}

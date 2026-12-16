using Clinic.Api.Data;
using Clinic.Api.Data.Entities;
using Clinic.Api.Exceptions;
using Clinic.Api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Api.Services;

public sealed class RoomUtilizationService(ClinicDbContext db) : IRoomUtilizationService
{
    public async Task<IReadOnlyList<RoomUtilizationAggregate>> GetAllAsync(CancellationToken cancellationToken) =>
        await db.RoomUtilizationAggregates.AsNoTracking()
            .OrderByDescending(x => x.CalculatedAt)
            .ToListAsync(cancellationToken);

    public async Task<RoomUtilizationAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await db.RoomUtilizationAggregates.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<RoomUtilizationAggregate> CalculateAsync(
        Guid roomId,
        DateTime periodStart,
        DateTime periodEnd,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        if (periodEnd <= periodStart)
            throw new BusinessRuleException("Utilization period end must be later than start.");
        if (periodEnd - periodStart > TimeSpan.FromDays(366))
            throw new BusinessRuleException("A utilization report cannot cover more than one year.");
        if (!await db.Rooms.AnyAsync(x => x.Id == roomId, cancellationToken))
            throw new BusinessRuleException("The selected room does not exist.");

        var appointments = await db.Appointments.AsNoTracking()
            .Where(x => x.RoomId == roomId && x.Status != "Cancelled" &&
                x.StartsAt < periodEnd && x.EndsAt > periodStart)
            .Select(x => new { x.StartsAt, x.EndsAt })
            .ToListAsync(cancellationToken);

        var maintenance = await db.MaintenanceTasks.AsNoTracking()
            .Where(x => x.RoomId == roomId && x.StartedAt.HasValue &&
                x.StartedAt < periodEnd && (x.ClosedAt ?? DateTime.UtcNow) > periodStart)
            .Select(x => new { StartedAt = x.StartedAt!.Value, EndedAt = x.ClosedAt ?? DateTime.UtcNow })
            .ToListAsync(cancellationToken);

        var occupiedIntervals = MergeIntervals(appointments.Select(x =>
            (Max(x.StartsAt, periodStart), Min(x.EndsAt, periodEnd))));
        var downtimeIntervals = MergeIntervals(maintenance.Select(x =>
            (Max(x.StartedAt, periodStart), Min(x.EndedAt, periodEnd))));

        var occupiedTicks = occupiedIntervals.Sum(x => (x.End - x.Start).Ticks);
        var downtimeTicks = downtimeIntervals.Sum(x => (x.End - x.Start).Ticks);
        var overlapTicks = SumOverlapTicks(occupiedIntervals, downtimeIntervals);
        var periodMinutes = (long)Math.Floor((periodEnd - periodStart).TotalMinutes);
        var downtimeMinutes = (int)Math.Min(
            periodMinutes,
            (long)Math.Floor(TimeSpan.FromTicks(downtimeTicks).TotalMinutes));
        var occupiedMinutes = (int)Math.Min(
            periodMinutes - downtimeMinutes,
            (long)Math.Floor(TimeSpan.FromTicks(Math.Max(0, occupiedTicks - overlapTicks)).TotalMinutes));

        var aggregate = await db.RoomUtilizationAggregates.FirstOrDefaultAsync(
            x => x.RoomId == roomId && x.PeriodStart == periodStart && x.PeriodEnd == periodEnd,
            cancellationToken);
        if (aggregate is null)
        {
            aggregate = new RoomUtilizationAggregate
            {
                Id = Guid.NewGuid(),
                RoomId = roomId,
                PeriodStart = periodStart,
                PeriodEnd = periodEnd
            };
            db.RoomUtilizationAggregates.Add(aggregate);
        }

        aggregate.OccupiedMinutes = occupiedMinutes;
        aggregate.DowntimeMinutes = downtimeMinutes;
        aggregate.CalculationSource = "AppointmentsAndMaintenance";
        aggregate.CalculatedAt = DateTime.UtcNow;
        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = actorId,
            Source = "Clinic.Api",
            Action = "Calculate",
            EntityType = "RoomUtilizationAggregate",
            EntityId = aggregate.Id,
            OccurredAt = DateTime.UtcNow,
            ChangeSummary = $"Utilization recalculated for room {roomId}"
        });
        await db.SaveChangesAsync(cancellationToken);
        return aggregate;
    }

    private static List<(DateTime Start, DateTime End)> MergeIntervals(IEnumerable<(DateTime Start, DateTime End)> intervals)
    {
        var ordered = intervals.Where(x => x.End > x.Start).OrderBy(x => x.Start).ToArray();
        var merged = new List<(DateTime Start, DateTime End)>();
        foreach (var interval in ordered)
        {
            if (merged.Count == 0 || interval.Start > merged[^1].End)
            {
                merged.Add(interval);
                continue;
            }

            var current = merged[^1];
            merged[^1] = (current.Start, Max(current.End, interval.End));
        }

        return merged;
    }

    private static long SumOverlapTicks(
        IReadOnlyList<(DateTime Start, DateTime End)> first,
        IReadOnlyList<(DateTime Start, DateTime End)> second)
    {
        long ticks = 0;
        var firstIndex = 0;
        var secondIndex = 0;
        while (firstIndex < first.Count && secondIndex < second.Count)
        {
            var start = Max(first[firstIndex].Start, second[secondIndex].Start);
            var end = Min(first[firstIndex].End, second[secondIndex].End);
            if (end > start)
                ticks += (end - start).Ticks;
            if (first[firstIndex].End <= second[secondIndex].End)
                firstIndex++;
            else
                secondIndex++;
        }

        return ticks;
    }

    private static DateTime Min(DateTime first, DateTime second) => first <= second ? first : second;

    private static DateTime Max(DateTime first, DateTime second) => first >= second ? first : second;
}

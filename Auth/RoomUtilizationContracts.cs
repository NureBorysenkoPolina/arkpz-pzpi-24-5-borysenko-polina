namespace Clinic.Api.Auth;

public sealed record CalculateRoomUtilizationRequest(Guid RoomId, DateTime PeriodStart, DateTime PeriodEnd);

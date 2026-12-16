namespace Clinic.Api.Auth;

public sealed record AssignMaintenanceTaskRequest(Guid UserId);

public sealed record CompleteMaintenanceTaskRequest(string CompletionSummary);

public sealed record BlockMaintenanceTaskRequest(string Reason);

public sealed record AddMaintenanceWorkLogRequest(string Description, DateTime? PerformedAt);

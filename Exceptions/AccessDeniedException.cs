namespace Clinic.Api.Exceptions;

public sealed class AccessDeniedException(string message) : Exception(message);

namespace Clinic.Api.Exceptions;

public sealed class BusinessRuleException(string message) : Exception(message);

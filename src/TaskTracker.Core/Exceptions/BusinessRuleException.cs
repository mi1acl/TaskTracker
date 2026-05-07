namespace TaskTracker.Core.Exceptions;

/// <summary>
/// Thrown when a domain business rule is violated.
/// Distinct from input-validation errors (which indicate a malformed request)
/// — a BusinessRuleException means the request was well-formed but semantically
/// invalid according to domain logic.
/// </summary>
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message) { }
}

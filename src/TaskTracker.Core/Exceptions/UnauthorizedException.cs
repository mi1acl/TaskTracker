namespace TaskTracker.Core.Exceptions;

/// <summary>Thrown when an authentication or authorisation failure occurs.</summary>
public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message) : base(message) { }
}

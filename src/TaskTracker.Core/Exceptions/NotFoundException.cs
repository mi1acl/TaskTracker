namespace TaskTracker.Core.Exceptions;

/// <summary>Thrown when a requested resource does not exist.</summary>
public class NotFoundException : Exception
{
    public NotFoundException(string entity, object id)
        : base($"{entity} with ID {id} was not found.") { }
}

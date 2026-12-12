namespace TaskPortal.Api.Exceptions;

/// <summary>
/// Thrown when an operation violates a uniqueness or referential integrity constraint.
/// </summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}

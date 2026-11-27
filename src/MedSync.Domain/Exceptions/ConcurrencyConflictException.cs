namespace MedSync.Domain.Exceptions;

/// <summary>
/// Thrown when a save loses a race with another request (for example two patients
/// claiming the same slot at the same moment). Maps to HTTP 409 Conflict.
/// </summary>
public class ConcurrencyConflictException : InvalidOperationException
{
    public ConcurrencyConflictException(string message, Exception? inner = null)
        : base(message, inner) { }
}

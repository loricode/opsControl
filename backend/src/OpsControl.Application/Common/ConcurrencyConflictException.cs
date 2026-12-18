namespace OpsControl.Application.Common;

/// <summary>
/// Dos peticiones leyeron el mismo registro y las dos quisieron guardarlo: la segunda pierde.
/// La define Application para no depender de EF Core; Infrastructure la lanza.
/// </summary>
public sealed class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException() { }

    public ConcurrencyConflictException(string message) : base(message) { }

    public ConcurrencyConflictException(string message, Exception innerException) : base(message, innerException) { }
}

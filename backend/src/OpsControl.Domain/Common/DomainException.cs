namespace OpsControl.Domain.Common;

/// <summary>
/// Se lanza cuando una operación rompe una regla del negocio (por ejemplo, cambiar una incidencia ya resuelta).
/// La API la traduce a un 409/422 con ProblemDetails; aquí solo decimos qué regla se rompió.
/// </summary>
public class DomainException : Exception
{
    public DomainException() { }

    public DomainException(string message) : base(message) { }

    public DomainException(string message, Exception innerException) : base(message, innerException) { }
}

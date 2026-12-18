namespace OpsControl.Domain.Common;

/// <summary>
/// La acción existe y la incidencia la admite, pero no a quien la pide. Se distingue de <see cref="DomainException"/>
/// porque la solución es otra: no corregir la petición, sino pedírselo a alguien con ese rol (403, no 409).
/// </summary>
public sealed class ForbiddenActionException : DomainException
{
    public ForbiddenActionException() { }

    public ForbiddenActionException(string message) : base(message) { }

    public ForbiddenActionException(string message, Exception innerException) : base(message, innerException) { }
}

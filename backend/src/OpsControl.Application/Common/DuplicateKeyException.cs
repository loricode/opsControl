namespace OpsControl.Application.Common;

/// <summary>
/// La base de datos rechazó un valor repetido (índice único). Pasa cuando dos peticiones simultáneas
/// superan la comprobación «¿ya existe?» antes de que la primera guarde: el índice es la última defensa.
/// La define Application para no depender de Npgsql; Infrastructure la lanza.
/// </summary>
public sealed class DuplicateKeyException : Exception
{
    public DuplicateKeyException() { }

    public DuplicateKeyException(string message) : base(message) { }

    public DuplicateKeyException(string message, Exception innerException) : base(message, innerException) { }
}

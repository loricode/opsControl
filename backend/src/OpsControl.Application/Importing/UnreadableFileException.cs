namespace OpsControl.Application.Importing;

/// <summary>
/// El archivo no se puede leer: no es un CSV o un Excel válido. Cada lector traduce las excepciones de su
/// librería a esta, y el procesador la convierte en un lote Rechazado con un motivo que el analista entiende.
/// </summary>
public sealed class UnreadableFileException : Exception
{
    public UnreadableFileException() { }

    public UnreadableFileException(string message) : base(message) { }

    public UnreadableFileException(string message, Exception innerException) : base(message, innerException) { }
}

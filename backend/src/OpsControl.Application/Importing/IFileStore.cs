namespace OpsControl.Application.Importing;

/// <summary>
/// Dónde espera el archivo mientras llega su turno. Hoy es una carpeta local; mañana puede ser un blob storage
/// sin que cambie ningún caso de uso.
/// </summary>
public interface IFileStore
{
    Task SaveAsync(string name, Stream content, CancellationToken cancellationToken);

    /// <exception cref="FileNotFoundException">El archivo ya no está.</exception>
    Stream OpenRead(string name);

    void Delete(string name);
}

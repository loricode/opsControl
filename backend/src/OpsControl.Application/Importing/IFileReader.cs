namespace OpsControl.Application.Importing;

/// <summary>
/// Lee un archivo y lo entrega como tabla. Application no sabe de CsvHelper ni de ClosedXML:
/// agregar un formato nuevo es agregar una implementación, sin tocar los casos de uso.
/// </summary>
public interface IFileReader
{
    /// <summary>Extensiones que entiende, con punto y en minúsculas: ".csv".</summary>
    IReadOnlyCollection<string> Extensions { get; }

    /// <exception cref="UnreadableFileException">El contenido no es un archivo válido de este formato.</exception>
    FileTable Read(Stream content);
}

/// <summary>Una fila con su número tal como lo ve el analista al abrir el archivo (la cabecera es la fila 1).</summary>
public sealed record FileRow(int Number, IReadOnlyDictionary<string, string> Values);

/// <summary>Cabeceras normalizadas y filas. Los valores llegan crudos: validarlos es trabajo del motor de reglas.</summary>
public sealed record FileTable(IReadOnlyList<string> Headers, IReadOnlyList<FileRow> Rows)
{
    /// <summary>
    /// " Cliente " y "cliente" son la misma columna. Lo comparten todos los lectores para que CSV y Excel
    /// se comporten igual; una cabecera vacía o repetida hace ilegible el archivo.
    /// </summary>
    public static IReadOnlyList<string> NormalizeHeaders(IEnumerable<string?> raw)
    {
        ArgumentNullException.ThrowIfNull(raw);

        var headers = raw.Select(h => (h ?? string.Empty).Trim().ToLowerInvariant()).ToList();
        if (headers.Count == 0 || headers.Exists(string.IsNullOrEmpty))
            throw new UnreadableFileException("La fila de cabeceras está vacía o tiene columnas sin nombre.");

        var repeated = headers.GroupBy(h => h).FirstOrDefault(g => g.Count() > 1);
        if (repeated is not null)
            throw new UnreadableFileException($"La columna {repeated.Key} está repetida.");

        return headers;
    }
}

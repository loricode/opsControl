using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using OpsControl.Application.Importing;

namespace OpsControl.Infrastructure.Importing;

/// <summary>CSV con CsvHelper: comillas, saltos de línea dentro de un campo y separadores los resuelve la librería.</summary>
internal sealed class CsvFileReader : IFileReader
{
    private static readonly CsvConfiguration Configuration = new(CultureInfo.InvariantCulture)
    {
        // Excel en español guarda los CSV con ";" porque la coma es el separador decimal
        DetectDelimiter = true,
        DetectDelimiterValues = [",", ";"],
    };

    public IReadOnlyCollection<string> Extensions { get; } = [".csv"];

    public FileTable Read(Stream content)
    {
        try
        {
            // leaveOpen: el stream es de quien lo abrió; detectEncoding: respeta el BOM de UTF-8 que pone Excel
            using var text = new StreamReader(content, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            using var csv = new CsvReader(text, Configuration);

            if (!csv.Read() || !csv.ReadHeader())
                throw new UnreadableFileException("El archivo no tiene fila de cabeceras.");
            var headers = FileTable.NormalizeHeaders(csv.HeaderRecord ?? []);

            var rows = new List<FileRow>();
            while (csv.Read())
            {
                // Leemos el registro crudo: una fila con menos campos no es un archivo roto, es un dato faltante (R1)
                var fields = csv.Parser.Record ?? [];
                var values = headers.Select((header, i) => (header, i < fields.Length ? fields[i] : string.Empty)).ToDictionary();
                rows.Add(new FileRow(csv.Parser.Row, values));
            }

            return new FileTable(headers, rows);
        }
        catch (CsvHelperException ex)
        {
            throw new UnreadableFileException($"el CSV está mal formado cerca de la fila {ex.Context?.Parser?.Row}.", ex);
        }
    }
}

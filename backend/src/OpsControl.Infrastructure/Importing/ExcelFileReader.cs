using System.Globalization;
using ClosedXML.Excel;
using OpsControl.Application.Importing;

namespace OpsControl.Infrastructure.Importing;

/// <summary>Excel (.xlsx) con ClosedXML: la primera hoja, con la cabecera en la primera fila usada.</summary>
internal sealed class ExcelFileReader : IFileReader
{
    public IReadOnlyCollection<string> Extensions { get; } = [".xlsx"];

    public FileTable Read(Stream content)
    {
        using var workbook = Open(content);
        var range = workbook.Worksheets.First().RangeUsed()
            ?? throw new UnreadableFileException("la primera hoja está vacía.");

        var headers = FileTable.NormalizeHeaders(range.FirstRow().Cells().Select(c => c.GetString()));
        // RowNumber() es la fila de la hoja: si hay filas en blanco, los números siguen siendo los que ve el analista
        var rows = range.RowsUsed().Skip(1).Select(row => new FileRow(row.RowNumber(), ValuesOf(row, headers))).ToList();

        return new FileTable(headers, rows);
    }

    private static Dictionary<string, string> ValuesOf(IXLRangeRow row, IReadOnlyList<string> headers) =>
        headers.Select((header, i) => (header, Text(row.Cell(i + 1)))).ToDictionary();

    private static XLWorkbook Open(Stream content)
    {
        try
        {
            return new XLWorkbook(content);
        }
        // Un .xlsx es un zip: si no lo es, o le falta una parte, ClosedXML falla al abrirlo
        catch (Exception ex) when (ex is InvalidDataException or FileFormatException or ArgumentException)
        {
            throw new UnreadableFileException("no es un Excel (.xlsx) válido.", ex);
        }
    }

    /// <summary>
    /// Excel guarda fechas y números con tipo, y el CSV los trae como texto. Los pasamos a un texto único
    /// (fecha ISO, número con punto) para que las reglas no dependan del formato ni de la cultura del servidor.
    /// </summary>
    private static string Text(IXLCell cell)
    {
        var value = cell.Value;
        if (value.IsDateTime)
        {
            var date = value.GetDateTime();   // la hora, solo si la tiene
            return date.ToString(date.TimeOfDay == TimeSpan.Zero ? "yyyy-MM-dd" : "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }

        return value.IsNumber ? value.GetNumber().ToString(CultureInfo.InvariantCulture) : cell.GetString();
    }
}

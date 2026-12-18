using System.Globalization;

namespace OpsControl.Application.Validation;

/// <summary>
/// Cómo se lee una fecha y un valor, en un solo sitio: si R2 y R5 leyeran la fecha distinto,
/// una misma fila podría ser válida para una y errónea para la otra.
/// Los lectores ya entregan todo en cultura invariante (fechas ISO, punto decimal), sea CSV o Excel.
/// </summary>
internal static class RuleValues
{
    public static bool TryDate(string value, out DateOnly date) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    public static bool TryAmount(string value, out decimal amount) =>
        decimal.TryParse(value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount);
}

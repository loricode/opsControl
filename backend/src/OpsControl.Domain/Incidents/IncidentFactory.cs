using System.Globalization;
using OpsControl.Domain.Importing;
using OpsControl.Domain.Reconciliation;

namespace OpsControl.Domain.Incidents;

/// <summary>
/// De un error o una diferencia a una incidencia: el título que leerá el analista y la prioridad.
/// Un solo sitio para las dos procedencias, así una incidencia se ve igual venga de donde venga.
/// </summary>
public static class IncidentFactory
{
    /// <summary>Desde este valor, una diferencia de conciliación es de prioridad alta.</summary>
    public const decimal HighPriorityAmount = 100_000m;

    private const int MaxTitle = 200;

    private static readonly NumberFormatInfo Money = new() { NumberGroupSeparator = ".", NumberDecimalSeparator = "," };

    public static Incident FromIssue(ValidationIssue issue, string orderNumber, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(issue);

        // Si lo que falta es justo el número de pedido, la fila es la única forma de encontrarlo
        var subject = string.IsNullOrWhiteSpace(orderNumber) ? $"Fila {issue.RowNumber}" : orderNumber;
        // Un pedido repetido ya se concilia con su primera fila; los demás errores lo dejan fuera hasta que se corrija
        var priority = issue.RuleCode == "R4" ? IncidentPriority.Low : IncidentPriority.Medium;
        return Incident.Open(Shorten($"{subject} · {issue.Message}"), issue.RuleCode, orderNumber, priority, issue.Id, at);
    }

    public static Incident FromDiscrepancy(Discrepancy discrepancy, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(discrepancy);

        var sales = discrepancy.SalesAmount ?? 0;
        var billing = discrepancy.BillingAmount ?? 0;
        var (rule, text) = discrepancy.Kind switch
        {
            DiscrepancyKind.MissingInBilling => ("C2", $"Venta de ${Format(sales)} sin factura"),
            DiscrepancyKind.MissingInSales => ("C3", $"Factura de ${Format(billing)} sin venta"),
            DiscrepancyKind.AmountMismatch => ("C4", $"La venta es de ${Format(sales)} y la factura de ${Format(billing)}"),
            _ => throw new ArgumentOutOfRangeException(nameof(discrepancy), discrepancy.Kind, "Diferencia sin regla."),
        };

        // El dinero en juego: si falta un lado es el valor entero; si están los dos, lo que los separa
        var atStake = Math.Abs(sales - billing);
        var priority = atStake >= HighPriorityAmount ? IncidentPriority.High : IncidentPriority.Medium;
        return Incident.Open(Shorten($"{discrepancy.Key} · {text}"), rule, discrepancy.Key, priority, discrepancy.Id, at);
    }

    private static string Format(decimal amount) => amount.ToString("#,0.##", Money);

    private static string Shorten(string text) => text.Length <= MaxTitle ? text : text[..(MaxTitle - 1)] + "…";
}

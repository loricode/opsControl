using OpsControl.Domain.Reconciliation;

namespace OpsControl.Application.Reconciliation;

public static class ReconciliationLimits
{
    /// <summary>Conciliar dos meses distintos daría miles de diferencias: se listan las primeras, el total va aparte.</summary>
    public const int MaxDiscrepanciesListed = 500;
}

/// <param name="Rule">El código de los requisitos (C2, C3 o C4): es como lo nombra el analista.</param>
public sealed record DiscrepancyDto(string Rule, DiscrepancyKind Kind, string Key, decimal? SalesAmount, decimal? BillingAmount)
{
    public static DiscrepancyDto From(Discrepancy discrepancy)
    {
        ArgumentNullException.ThrowIfNull(discrepancy);
        return new(RuleOf(discrepancy.Kind), discrepancy.Kind, discrepancy.Key, discrepancy.SalesAmount, discrepancy.BillingAmount);
    }

    internal static string RuleOf(DiscrepancyKind kind) => kind switch
    {
        DiscrepancyKind.MissingInBilling => "C2",
        DiscrepancyKind.MissingInSales => "C3",
        DiscrepancyKind.AmountMismatch => "C4",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Diferencia sin regla."),
    };
}

public sealed record ReconciliationDto(
    Guid Id,
    Guid SalesBatchId,
    Guid BillingBatchId,
    decimal Tolerance,
    DateTimeOffset CreatedAt,
    int MatchedOrders,
    int ExcludedOrders,
    int TotalDiscrepancies,
    IReadOnlyDictionary<string, int> ByRule,
    IReadOnlyList<DiscrepancyDto> Discrepancies)
{
    public static ReconciliationDto From(ReconciliationRun run)
    {
        ArgumentNullException.ThrowIfNull(run);

        var all = run.Discrepancies.Select(DiscrepancyDto.From)
            .OrderBy(d => d.Rule, StringComparer.Ordinal).ThenBy(d => d.Key, StringComparer.Ordinal).ToList();
        return new(run.Id, run.SalesBatchId, run.BillingBatchId, run.Tolerance, run.CreatedAt,
            run.MatchedOrders, run.ExcludedOrders, all.Count,
            all.GroupBy(d => d.Rule).ToDictionary(g => g.Key, g => g.Count()),
            [.. all.Take(ReconciliationLimits.MaxDiscrepanciesListed)]);
    }
}

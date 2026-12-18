using OpsControl.Domain.Common;

namespace OpsControl.Domain.Reconciliation;

/// <summary>Una diferencia encontrada al conciliar (C2, C3 o C4). Cada una abrirá una incidencia.</summary>
public sealed class Discrepancy : Entity
{
    private Discrepancy() { }

    public Guid ReconciliationRunId { get; private set; }
    public DiscrepancyKind Kind { get; private set; }
    public string Key { get; private set; } = string.Empty;
    public decimal? SalesAmount { get; private set; }
    public decimal? BillingAmount { get; private set; }

    internal static Discrepancy Create(Guid runId, DiscrepancyKind kind, string key, decimal? salesAmount, decimal? billingAmount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        // Cada tipo exige los montos que lo definen: así no puede existir un "C2" que sí tenga factura
        var valid = kind switch
        {
            DiscrepancyKind.MissingInBilling => salesAmount is not null && billingAmount is null,
            DiscrepancyKind.MissingInSales => salesAmount is null && billingAmount is not null,
            DiscrepancyKind.AmountMismatch => salesAmount is not null && billingAmount is not null,
            _ => false,
        };
        if (!valid)
            throw new DomainException($"Los montos no corresponden a una diferencia de tipo {kind}.");

        return new Discrepancy { ReconciliationRunId = runId, Kind = kind, Key = key.Trim(), SalesAmount = salesAmount, BillingAmount = billingAmount };
    }
}

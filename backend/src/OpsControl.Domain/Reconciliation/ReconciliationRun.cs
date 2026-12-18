using OpsControl.Domain.Common;

namespace OpsControl.Domain.Reconciliation;

/// <summary>
/// Una ejecución de conciliación entre un lote de ventas y uno de facturación.
/// Guarda la tolerancia con la que se ejecutó: si mañana cambia, los resultados de hoy siguen explicándose.
/// </summary>
public sealed class ReconciliationRun : AuditableEntity
{
    /// <summary>Tolerancia por redondeo acordada en los requisitos: $1.</summary>
    public const decimal DefaultTolerance = 1m;

    // C1: V-1002 y v-1002 son el mismo pedido
    private static readonly StringComparer KeyComparer = StringComparer.OrdinalIgnoreCase;

    private readonly List<Discrepancy> _discrepancies = [];

    private ReconciliationRun() { }

    public Guid SalesBatchId { get; private set; }
    public Guid BillingBatchId { get; private set; }
    public decimal Tolerance { get; private set; }

    /// <summary>Pedidos presentes en las dos fuentes con el mismo valor, salvo la tolerancia.</summary>
    public int MatchedOrders { get; private set; }

    /// <summary>C5: pedidos que no se compararon porque ya tienen errores de validación.</summary>
    public int ExcludedOrders { get; private set; }

    public IReadOnlyCollection<Discrepancy> Discrepancies => _discrepancies.AsReadOnly();

    public static ReconciliationRun Start(Guid salesBatchId, Guid billingBatchId, decimal tolerance = DefaultTolerance)
    {
        if (salesBatchId == billingBatchId)
            throw new DomainException("No se puede conciliar un lote contra sí mismo.");
        ArgumentOutOfRangeException.ThrowIfNegative(tolerance);

        return new ReconciliationRun { SalesBatchId = salesBatchId, BillingBatchId = billingBatchId, Tolerance = tolerance };
    }

    /// <summary>Cruza las dos fuentes por pedido y clasifica cada diferencia (reglas C1 a C5 de docs/requisitos.md).</summary>
    public void Compare(IEnumerable<ReconciliationEntry> sales, IEnumerable<ReconciliationEntry> billing)
    {
        if (MatchedOrders + ExcludedOrders + _discrepancies.Count > 0)
            throw new DomainException("Esta conciliación ya se ejecutó: para repetirla se crea otra.");

        var sold = AmountByOrder(sales);
        var billed = AmountByOrder(billing);

        // La unión de las dos listas: recorrer solo las ventas dejaría sin ver las facturas sin venta (C3)
        foreach (var key in sold.Keys.Union(billed.Keys, KeyComparer))
        {
            var inSales = sold.TryGetValue(key, out var salesAmount);
            var inBilling = billed.TryGetValue(key, out var billingAmount);

            // C5 va primero: si no, una venta con la fecha mala saldría como "factura sin venta"
            if ((inSales && salesAmount is null) || (inBilling && billingAmount is null))
                ExcludedOrders++;
            else if (!inBilling)
                AddDiscrepancy(DiscrepancyKind.MissingInBilling, key, salesAmount, null);
            else if (!inSales)
                AddDiscrepancy(DiscrepancyKind.MissingInSales, key, null, billingAmount);
            else if (Math.Abs(salesAmount!.Value - billingAmount!.Value) > Tolerance)
                AddDiscrepancy(DiscrepancyKind.AmountMismatch, key, salesAmount, billingAmount);
            else
                MatchedOrders++;
        }
    }

    /// <summary>
    /// Un valor por pedido; null si el pedido aparece pero ninguna de sus filas sirve.
    /// No es lo mismo que no aparecer: lo primero se excluye, lo segundo es una diferencia.
    /// </summary>
    private static Dictionary<string, decimal?> AmountByOrder(IEnumerable<ReconciliationEntry> entries) =>
        entries.Where(e => !string.IsNullOrWhiteSpace(e.Key))
            .GroupBy(e => e.Key.Trim(), KeyComparer)
            .ToDictionary(
                g => g.Key,
                g => g.Any(e => e.IsUsable) ? g.Where(e => e.IsUsable).Sum(e => e.Amount) : null,
                KeyComparer);

    public Discrepancy AddDiscrepancy(DiscrepancyKind kind, string key, decimal? salesAmount, decimal? billingAmount)
    {
        var discrepancy = Discrepancy.Create(Id, kind, key, salesAmount, billingAmount);
        _discrepancies.Add(discrepancy);
        return discrepancy;
    }
}

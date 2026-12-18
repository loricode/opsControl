namespace OpsControl.Domain.Reconciliation;

/// <summary>Los tres tipos de diferencia de docs/requisitos.md.</summary>
public enum DiscrepancyKind
{
    /// <summary>C2: la venta existe y no tiene factura.</summary>
    MissingInBilling,

    /// <summary>C3: la factura existe y no tiene venta.</summary>
    MissingInSales,

    /// <summary>C4: las dos existen y el valor difiere más que la tolerancia.</summary>
    AmountMismatch,
}

namespace OpsControl.Domain.Reconciliation;

/// <summary>
/// Una fila de ventas o de facturación, reducida a lo que importa para conciliar.
/// No lleva la fecha a propósito: facturar una venta al día siguiente es normal, no una diferencia.
/// </summary>
/// <param name="Key">El número de pedido (C1).</param>
/// <param name="Amount">Null si el valor no se pudo leer: posible si la fuente tiene R3 desactivada.</param>
/// <param name="HasErrors">La fila incumplió alguna regla R1–R5.</param>
public sealed record ReconciliationEntry(string Key, decimal? Amount, bool HasErrors = false)
{
    public bool IsUsable => !HasErrors && Amount is not null;
}

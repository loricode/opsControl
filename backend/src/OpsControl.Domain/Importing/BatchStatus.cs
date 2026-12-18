namespace OpsControl.Domain.Importing;

/// <summary>Estados de un lote (HU-01): Pendiente → Procesado, o Rechazado si el archivo no sirve.</summary>
public enum BatchStatus
{
    Pending,
    Processed,
    Rejected,
}

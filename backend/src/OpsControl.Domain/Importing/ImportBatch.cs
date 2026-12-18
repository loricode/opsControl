using OpsControl.Domain.Common;

namespace OpsControl.Domain.Importing;

/// <summary>
/// Un archivo importado. Se crea Pendiente al subirlo y se procesa en segundo plano (HU-01).
/// Las transiciones de estado viven aquí, no en la API: así ninguna capa puede saltárselas.
/// </summary>
public sealed class ImportBatch : AuditableEntity
{
    private ImportBatch() { }

    public Guid DataSourceId { get; private set; }
    public string FileName { get; private set; } = string.Empty;
    public string UploadedBy { get; private set; } = string.Empty;
    public BatchStatus Status { get; private set; } = BatchStatus.Pending;
    public int TotalRows { get; private set; }
    public int InvalidRows { get; private set; }
    public string? RejectionReason { get; private set; }

    // Se calcula: si se guardara, podría contradecir a los otros dos números
    public int ValidRows => TotalRows - InvalidRows;

    public static ImportBatch Create(Guid dataSourceId, string fileName, Actor uploadedBy)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(uploadedBy);

        return new ImportBatch { DataSourceId = dataSourceId, FileName = fileName.Trim(), UploadedBy = uploadedBy.Name };
    }

    public void MarkProcessed(int totalRows, int invalidRows)
    {
        EnsurePending();
        ArgumentOutOfRangeException.ThrowIfNegative(totalRows);
        ArgumentOutOfRangeException.ThrowIfNegative(invalidRows);
        if (invalidRows > totalRows)
            throw new DomainException("Un lote no puede tener más filas con error que filas en total.");

        TotalRows = totalRows;
        InvalidRows = invalidRows;
        Status = BatchStatus.Processed;
    }

    /// <summary>Archivo vacío, con columnas distintas o demasiado grande (criterios de HU-01).</summary>
    public void Reject(string reason)
    {
        EnsurePending();
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        RejectionReason = reason.Trim();
        Status = BatchStatus.Rejected;
    }

    private void EnsurePending()
    {
        if (Status != BatchStatus.Pending)
            throw new DomainException($"El lote {FileName} ya está {Status} y no se puede volver a procesar.");
    }
}

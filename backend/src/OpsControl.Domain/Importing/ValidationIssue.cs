using OpsControl.Domain.Common;

namespace OpsControl.Domain.Importing;

/// <summary>
/// Un error de validación: qué regla falló, en qué fila, en qué columna y con qué valor (HU-02).
/// Es inmutable: un error encontrado no se edita; si el dato se corrige, llega en un lote nuevo.
/// </summary>
public sealed class ValidationIssue : Entity
{
    private ValidationIssue() { }

    public Guid ImportBatchId { get; private set; }
    public Guid ImportRecordId { get; private set; }
    public int RowNumber { get; private set; }
    public string RuleCode { get; private set; } = string.Empty;
    public string Column { get; private set; } = string.Empty;
    public string? Value { get; private set; }
    public string Message { get; private set; } = string.Empty;

    public static ValidationIssue For(ImportRecord record, string ruleCode, string column, string? value, string message)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentException.ThrowIfNullOrWhiteSpace(ruleCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(column);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        record.MarkWithErrors();
        return new ValidationIssue
        {
            ImportBatchId = record.ImportBatchId,
            ImportRecordId = record.Id,
            RowNumber = record.RowNumber,
            RuleCode = ruleCode,
            Column = column,
            Value = value,
            Message = message,
        };
    }
}

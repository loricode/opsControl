using OpsControl.Domain.Importing;

namespace OpsControl.Application.Validation;

/// <summary>
/// Base para las reglas que miran cada fila por separado (R1, R2, R3, R5): recorren el lote por ellas
/// y cada regla solo escribe qué revisa en una fila.
/// </summary>
public abstract class RowRule : IValidationRule
{
    public abstract string Code { get; }

    public abstract string Description { get; }

    public IEnumerable<RuleViolation> Check(IReadOnlyList<ImportRecord> records, ValidationContext context) =>
        records.SelectMany(record => CheckRow(record, context));

    protected abstract IEnumerable<RuleViolation> CheckRow(ImportRecord record, ValidationContext context);

    /// <summary>El valor sin espacios alrededor: " 2026-11-03 " es una fecha válida mal copiada, no un error.</summary>
    protected static string ValueOf(ImportRecord record, string column) =>
        record.Values.GetValueOrDefault(column, string.Empty).Trim();
}

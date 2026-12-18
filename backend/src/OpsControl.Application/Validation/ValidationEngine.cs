using OpsControl.Domain.Importing;

namespace OpsControl.Application.Validation;

/// <summary>
/// Compone las reglas: aplica las que la fuente tiene activas (HU-08) y convierte lo que encuentran en errores.
/// No conoce ninguna regla concreta; las recibe por inyección de dependencias.
/// </summary>
public sealed class ValidationEngine(IEnumerable<IValidationRule> rules)
{
    // La columna value de validation_issues admite 500 caracteres: un valor más largo se recorta, no tumba el lote
    private const int MaxValueLength = 500;

    public IReadOnlyList<IValidationRule> Rules { get; } = [.. rules];

    public IReadOnlyList<ValidationIssue> Validate(IReadOnlyList<ImportRecord> records, ValidationContext context, IReadOnlySet<string> enabledCodes) =>
    [
        .. Rules.Where(rule => enabledCodes.Contains(rule.Code))
            .SelectMany(rule => rule.Check(records, context).Select(violation =>
                // ValidationIssue.For también marca la fila con errores: así queda fuera de la conciliación (C5)
                ValidationIssue.For(violation.Record, rule.Code, violation.Column, Truncate(violation.Value), violation.Message))),
    ];

    private static string? Truncate(string? value) =>
        value is { Length: > MaxValueLength } ? value[..MaxValueLength] : value;
}

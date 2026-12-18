using OpsControl.Application.Importing;
using OpsControl.Domain.Importing;

namespace OpsControl.Application.Validation;

/// <summary>
/// Una regla de docs/requisitos.md (R1–R5) como estrategia: el motor no sabe qué revisa cada una,
/// solo le entrega las filas. Una regla nueva es una clase nueva; el motor no se toca.
/// Recibe el lote entero, no una fila, porque hay reglas como R4 (repetidos) que comparan filas entre sí.
/// </summary>
public interface IValidationRule
{
    /// <summary>El código que se guarda en cada error y con el que el administrador la activa o desactiva.</summary>
    string Code { get; }

    string Description { get; }

    IEnumerable<RuleViolation> Check(IReadOnlyList<ImportRecord> records, ValidationContext context);
}

/// <summary>Lo que la regla encontró. El motor lo convierte en un ValidationIssue con el código de la regla.</summary>
public sealed record RuleViolation(ImportRecord Record, string Column, string? Value, string Message);

/// <summary>Lo que una regla necesita saber además de las filas: qué columna es cuál y cuándo se importó el lote.</summary>
public sealed record ValidationContext(SourceLayout Layout, DateOnly ImportDate);

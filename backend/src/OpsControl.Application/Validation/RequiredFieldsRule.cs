using OpsControl.Domain.Importing;

namespace OpsControl.Application.Validation;

/// <summary>R1: las columnas obligatorias de la fuente no pueden venir vacías. Un error por columna vacía.</summary>
public sealed class RequiredFieldsRule : RowRule
{
    public override string Code => "R1";

    public override string Description => "Los campos obligatorios no pueden estar vacíos.";

    protected override IEnumerable<RuleViolation> CheckRow(ImportRecord record, ValidationContext context) =>
        context.Layout.RequiredColumns
            .Where(column => ValueOf(record, column).Length == 0)
            .Select(column => new RuleViolation(record, column, string.Empty, $"La columna {column} es obligatoria."));
}

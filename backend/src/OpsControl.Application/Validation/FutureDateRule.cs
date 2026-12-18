using System.Globalization;
using OpsControl.Domain.Importing;

namespace OpsControl.Application.Validation;

/// <summary>R5: la fecha no es posterior al día en que se importó el lote. Una venta de mañana no ha ocurrido.</summary>
public sealed class FutureDateRule : RowRule
{
    public override string Code => "R5";

    public override string Description => "La fecha no es posterior a la fecha de importación.";

    protected override IEnumerable<RuleViolation> CheckRow(ImportRecord record, ValidationContext context)
    {
        var column = context.Layout.DateColumn;
        var value = ValueOf(record, column);
        // Solo fechas que R2 acepta: una fecha imposible no es "futura", es inválida
        if (RuleValues.TryDate(value, out var date) && date > context.ImportDate)
        {
            var imported = context.ImportDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            yield return new(record, column, value, $"La fecha {value} es posterior a la importación ({imported}).");
        }
    }
}

using OpsControl.Domain.Importing;

namespace OpsControl.Application.Validation;

/// <summary>R2: la fecha existe y está en formato AAAA-MM-DD. 2026-02-31 y 03/11/2026 no pasan.</summary>
public sealed class DateFormatRule : RowRule
{
    public override string Code => "R2";

    public override string Description => "La fecha es real y está en formato AAAA-MM-DD.";

    protected override IEnumerable<RuleViolation> CheckRow(ImportRecord record, ValidationContext context)
    {
        var column = context.Layout.DateColumn;
        var value = ValueOf(record, column);
        // Vacía no es asunto de R2: ya lo informa R1. Cada error lo cuenta una sola regla
        if (value.Length > 0 && !RuleValues.TryDate(value, out _))
            yield return new(record, column, value, $"La fecha '{value}' no existe o no está en formato AAAA-MM-DD.");
    }
}

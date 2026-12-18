using OpsControl.Domain.Importing;

namespace OpsControl.Application.Validation;

/// <summary>R3: el valor es un número mayor que 0 y como máximo 100.000.000.</summary>
public sealed class AmountRangeRule : RowRule
{
    public const decimal Max = 100_000_000m;

    public override string Code => "R3";

    public override string Description => "El valor es un número mayor que 0 y como máximo 100.000.000.";

    protected override IEnumerable<RuleViolation> CheckRow(ImportRecord record, ValidationContext context)
    {
        var column = context.Layout.AmountColumn;
        var value = ValueOf(record, column);
        if (value.Length == 0)
            yield break; // es R1

        if (!RuleValues.TryAmount(value, out var amount))
            yield return new(record, column, value, $"El valor '{value}' no es un número.");
        else if (amount <= 0 || amount > Max)
            yield return new(record, column, value, $"El valor {value} debe ser mayor que 0 y como máximo 100.000.000.");
    }
}

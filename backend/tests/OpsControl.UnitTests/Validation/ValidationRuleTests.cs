using OpsControl.Application.Importing;
using OpsControl.Application.Validation;
using OpsControl.Domain.Importing;

namespace OpsControl.UnitTests.Validation;

/// <summary>Las cinco reglas por separado, con los ejemplos válidos e inválidos de docs/requisitos.md.</summary>
public class ValidationRuleTests
{
    private static readonly ValidationContext Context = new(SourceLayout.Sales, ImportDate: new DateOnly(2026, 11, 30));

    [Fact]
    public void R1ReportsEachEmptyRequiredColumnButNotTheOptionalSeller()
    {
        var row = Rules.Row(2, cliente: " ", valor: "", vendedor: "");

        var violations = new RequiredFieldsRule().Check([row], Context).ToList();

        Assert.Equal(["cliente", "valor"], violations.Select(v => v.Column));
    }

    [Theory]
    [InlineData("2026-11-03", true)]
    [InlineData(" 2026-11-03 ", true)] // espacios de más al copiar: no es un error
    [InlineData("2026-02-31", false)]  // no existe
    [InlineData("03/11/2026", false)]  // formato de la hoja en español
    [InlineData("2026-11-03 10:00:00", false)]
    public void R2AcceptsOnlyRealIsoDates(string fecha, bool valid)
    {
        var violations = new DateFormatRule().Check([Rules.Row(2, fecha: fecha)], Context);

        Assert.Equal(valid, !violations.Any());
    }

    [Theory]
    [InlineData("830000", true)]
    [InlineData("560000.40", true)]
    [InlineData("100000000", true)]   // el máximo entra
    [InlineData("100000000.01", false)]
    [InlineData("0", false)]
    [InlineData("-40000", false)]
    [InlineData("abc", false)]
    [InlineData("1.250.000", false)]  // separador de miles: el lector ya entrega punto decimal
    public void R3AcceptsPositiveAmountsUpToTheMaximum(string valor, bool valid)
    {
        var violations = new AmountRangeRule().Check([Rules.Row(2, valor: valor)], Context);

        Assert.Equal(valid, !violations.Any());
    }

    [Fact]
    public void FormatRulesLeaveEmptyValuesToR1()
    {
        // Una celda vacía es UN error (R1), no tres: cada error lo cuenta una sola regla
        var row = Rules.Row(2, fecha: "", valor: "");
        IValidationRule[] formatRules = [new DateFormatRule(), new AmountRangeRule(), new FutureDateRule()];

        Assert.All(formatRules, rule => Assert.Empty(rule.Check([row], Context)));
    }

    [Fact]
    public void R4FlagsOnlyTheRepeatsAndCitesTheFirstRow()
    {
        IReadOnlyList<ImportRecord> rows = [Rules.Row(2, pedido: "V-1001"), Rules.Row(3, pedido: "V-1002"), Rules.Row(4, pedido: "v-1002"), Rules.Row(5, pedido: "V-1002")];

        var violations = new DuplicateKeyRule().Check(rows, Context).ToList();

        Assert.Equal([4, 5], violations.Select(v => v.Record.RowNumber));
        Assert.Equal("El pedido v-1002 ya aparece en la fila 3.", violations[0].Message);
    }

    [Theory]
    [InlineData("2026-11-30", true)]  // el mismo día de la importación vale
    [InlineData("2026-12-01", false)]
    [InlineData("2027-01-15", false)]
    [InlineData("2026-02-31", true)]  // imposible: es R2, no R5
    public void R5RejectsDatesAfterTheImport(string fecha, bool valid)
    {
        var violations = new FutureDateRule().Check([Rules.Row(2, fecha: fecha)], Context);

        Assert.Equal(valid, !violations.Any());
    }
}

using OpsControl.Domain.Common;
using OpsControl.Domain.Reconciliation;

namespace OpsControl.UnitTests.Reconciliation;

/// <summary>Las reglas C1–C5 de docs/requisitos.md y sus casos límite. Se escribieron antes que el código.</summary>
public class CompareTests
{
    [Fact]
    public void SameOrderAndAmountIsAMatch()
    {
        var run = Compare([Row("V-1", 100)], [Row("V-1", 100)]);

        Assert.Empty(run.Discrepancies);
        Assert.Equal(1, run.MatchedOrders);
    }

    [Fact]
    public void C2SaleWithoutInvoice()
    {
        var found = Assert.Single(Compare([Row("V-1008", 78_000)], []).Discrepancies);

        Assert.Equal((DiscrepancyKind.MissingInBilling, "V-1008", 78_000m, null), (found.Kind, found.Key, found.SalesAmount, found.BillingAmount));
    }

    [Fact]
    public void C3InvoiceWithoutSale()
    {
        var found = Assert.Single(Compare([], [Row("V-1099", 120_000)]).Discrepancies);

        Assert.Equal((DiscrepancyKind.MissingInSales, "V-1099", null, 120_000m), (found.Kind, found.Key, found.SalesAmount, found.BillingAmount));
    }

    [Theory]
    [InlineData("560000", "560000.40", false)] // el redondeo del archivo de ejemplo
    [InlineData("100", "101", false)]          // exactamente $1: entra en la tolerancia
    [InlineData("100", "101.01", true)]        // un centavo más: ya no
    [InlineData("101.01", "100", true)]        // y da igual cuál sea el mayor
    [InlineData("2100000", "2000000", true)]
    public void C4OnlyBeyondTheTolerance(string sales, string billing, bool isDifferent)
    {
        var run = Compare([Row("V-1", Money(sales))], [Row("V-1", Money(billing))]);

        Assert.Equal(isDifferent, run.Discrepancies.Any(d => d.Kind == DiscrepancyKind.AmountMismatch));
        Assert.Equal(isDifferent ? 0 : 1, run.MatchedOrders);
    }

    [Fact]
    public void C1IgnoresCase()
    {
        var run = Compare([Row("V-1002", 100)], [Row("v-1002", 100)]);

        Assert.Empty(run.Discrepancies);
    }

    [Theory]
    [InlineData(true, false)] // la venta tiene el error
    [InlineData(false, true)] // lo tiene la factura
    [InlineData(true, true)]
    public void C5AnInvalidOrderIsLeftOutOfBothSides(bool saleHasErrors, bool invoiceHasErrors)
    {
        var run = Compare([Row("V-1003", 415_000, saleHasErrors)], [Row("V-1003", 415_000, invoiceHasErrors)]);

        Assert.Empty(run.Discrepancies);
        Assert.Equal((0, 1), (run.MatchedOrders, run.ExcludedOrders));
    }

    [Fact]
    public void ARepeatedRowDoesNotExcludeTheOriginal()
    {
        // R4 marca solo la repetición: el pedido tiene una fila válida y se concilia con ella
        var run = Compare([Row("V-1002", 830_000), Row("V-1002", 830_000, hasErrors: true)], [Row("V-1002", 830_000)]);

        Assert.Empty(run.Discrepancies);
        Assert.Equal((1, 0), (run.MatchedOrders, run.ExcludedOrders));
    }

    [Fact]
    public void SeveralValidRowsOfAnOrderAreAdded()
    {
        // Solo pasa si la fuente tiene R4 desactivada: un pedido facturado en dos partes
        var run = Compare([Row("V-1", 100)], [Row("V-1", 60), Row("V-1", 40)]);

        Assert.Empty(run.Discrepancies);
        Assert.Equal(1, run.MatchedOrders);
    }

    [Fact]
    public void AnUnreadableAmountIsLeftOutInsteadOfCountingAsZero()
    {
        var run = Compare([Row("V-1", null)], [Row("V-1", 100)]);

        Assert.Empty(run.Discrepancies);
        Assert.Equal(1, run.ExcludedOrders);
    }

    [Fact]
    public void RowsWithoutOrderNumberAreIgnored()
    {
        var run = Compare([Row("", 100, hasErrors: true)], [Row("", 100)]);

        Assert.Empty(run.Discrepancies);
        Assert.Equal(0, run.ExcludedOrders);
    }

    [Fact]
    public void ARunIsComparedOnlyOnce()
    {
        var run = Compare([Row("V-1", 100)], []);

        Assert.Throws<DomainException>(() => run.Compare([Row("V-2", 100)], []));
    }

    private static ReconciliationRun Compare(ReconciliationEntry[] sales, ReconciliationEntry[] billing)
    {
        var run = ReconciliationRun.Start(Guid.CreateVersion7(), Guid.CreateVersion7());
        run.Compare(sales, billing);
        return run;
    }

    private static ReconciliationEntry Row(string key, decimal? amount, bool hasErrors = false) => new(key, amount, hasErrors);

    private static decimal Money(string text) => decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
}

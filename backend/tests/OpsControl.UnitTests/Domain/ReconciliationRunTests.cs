using OpsControl.Domain.Common;
using OpsControl.Domain.Reconciliation;

namespace OpsControl.UnitTests.Domain;

public class ReconciliationRunTests
{
    [Fact]
    public void RunUsesOneDollarToleranceByDefault()
    {
        var run = ReconciliationRun.Start(Guid.CreateVersion7(), Guid.CreateVersion7());

        Assert.Equal(1m, run.Tolerance);
    }

    [Theory]
    [InlineData(DiscrepancyKind.MissingInBilling, null, null)]
    [InlineData(DiscrepancyKind.MissingInBilling, 78000, 78000)]
    [InlineData(DiscrepancyKind.MissingInSales, 100, 100)]
    [InlineData(DiscrepancyKind.AmountMismatch, 2100000, null)]
    public void DiscrepancyAmountsMustMatchItsKind(DiscrepancyKind kind, int? sales, int? billing)
    {
        var run = ReconciliationRun.Start(Guid.CreateVersion7(), Guid.CreateVersion7());

        Assert.Throws<DomainException>(() => run.AddDiscrepancy(kind, "V-1006", sales, billing));
    }

    [Fact]
    public void ValidDiscrepancyIsAddedToTheRun()
    {
        var run = ReconciliationRun.Start(Guid.CreateVersion7(), Guid.CreateVersion7());

        run.AddDiscrepancy(DiscrepancyKind.AmountMismatch, "V-1006", 2_100_000m, 2_000_000m);

        Assert.Single(run.Discrepancies);
    }
}

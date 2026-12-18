using OpsControl.Domain.Importing;
using OpsControl.Domain.Incidents;
using OpsControl.Domain.Reconciliation;

namespace OpsControl.UnitTests.Incidents;

public class IncidentFactoryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(78_000, null, "C2", IncidentPriority.Medium, "V-1 · Venta de $78.000 sin factura")]
    [InlineData(null, 120_000, "C3", IncidentPriority.High, "V-1 · Factura de $120.000 sin venta")]
    // Lo que pesa es la diferencia, no el valor: $100.000 exactos ya son prioridad alta
    [InlineData(2_100_000, 2_000_000, "C4", IncidentPriority.High, "V-1 · La venta es de $2.100.000 y la factura de $2.000.000")]
    [InlineData(2_100_000, 2_000_001, "C4", IncidentPriority.Medium, "V-1 · La venta es de $2.100.000 y la factura de $2.000.001")]
    public void DifferencesArePrioritizedByTheMoneyAtStake(int? sales, int? billing, string rule, IncidentPriority priority, string title)
    {
        var run = ReconciliationRun.Start(Guid.CreateVersion7(), Guid.CreateVersion7());
        var kind = sales is null ? DiscrepancyKind.MissingInSales : billing is null ? DiscrepancyKind.MissingInBilling : DiscrepancyKind.AmountMismatch;

        var incident = IncidentFactory.FromDiscrepancy(run.AddDiscrepancy(kind, "V-1", sales, billing), Now);

        Assert.Equal((rule, priority, title), (incident.RuleCode, incident.Priority, incident.Title));
    }

    [Theory]
    [InlineData("R1", IncidentPriority.Medium)]
    [InlineData("R4", IncidentPriority.Low)] // el pedido ya se concilia con su primera fila
    public void ValidationErrorsTakeTheirPriorityFromTheRule(string rule, IncidentPriority priority) =>
        Assert.Equal(priority, IncidentFactory.FromIssue(Issue("V-1", rule, "Mensaje"), "V-1", Now).Priority);

    [Fact]
    public void WithoutOrderNumberTheTitleNamesTheRow() =>
        Assert.Equal("Fila 7 · La columna pedido es obligatoria.",
            IncidentFactory.FromIssue(Issue("", "R1", "La columna pedido es obligatoria."), "", Now).Title);

    [Fact]
    public void AVeryLongValueDoesNotBreakTheTitle() =>
        Assert.Equal(200, IncidentFactory.FromIssue(Issue("V-1", "R2", new string('x', 600)), "V-1", Now).Title.Length);

    private static ValidationIssue Issue(string key, string rule, string message) =>
        ValidationIssue.For(ImportRecord.Create(Guid.CreateVersion7(), 7, key, new Dictionary<string, string>()), rule, "fecha", null, message);
}

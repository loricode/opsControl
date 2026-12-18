using OpsControl.Application.Importing;
using OpsControl.Application.Validation;

namespace OpsControl.UnitTests.Validation;

public class ValidationEngineTests
{
    private static readonly ValidationContext Context = new(SourceLayout.Sales, new DateOnly(2026, 11, 30));
    private static readonly HashSet<string> AllRules = ["R1", "R2", "R3", "R4", "R5"];

    [Fact]
    public void ARowThatBreaksTwoRulesHasTwoIssuesAndIsMarked()
    {
        // HU-02: "si una fila incumple dos reglas, se registran dos errores, uno por regla"
        var row = Rules.Row(2, fecha: "2027-01-15", valor: "-5");

        var issues = Rules.Engine().Validate([row], Context, AllRules);

        Assert.Equal(["R3", "R5"], issues.Select(i => i.RuleCode).Order());
        Assert.All(issues, issue => Assert.Equal(2, issue.RowNumber));
        Assert.True(row.HasErrors);
    }

    [Fact]
    public void ADisabledRuleDoesNotRun()
    {
        var row = Rules.Row(2, fecha: "2027-01-15");

        var issues = Rules.Engine().Validate([row], Context, enabledCodes: new HashSet<string> { "R1", "R2", "R3", "R4" });

        Assert.Empty(issues);
        Assert.False(row.HasErrors);
    }

    [Fact]
    public void AValidRowHasNoIssues()
    {
        var row = Rules.Row(2);

        Assert.Empty(Rules.Engine().Validate([row], Context, AllRules));
        Assert.False(row.HasErrors);
    }

    [Fact]
    public void AHugeValueIsCutToFitTheColumn()
    {
        var row = Rules.Row(2, valor: new string('9', 2000));

        var issue = Assert.Single(Rules.Engine().Validate([row], Context, AllRules));

        Assert.Equal(500, issue.Value!.Length);
    }

    [Fact]
    public void EveryRuleHasItsOwnCode()
    {
        var codes = Rules.Engine().Rules.Select(r => r.Code).ToList();

        Assert.Equal(codes.Count, codes.Distinct().Count());
    }
}

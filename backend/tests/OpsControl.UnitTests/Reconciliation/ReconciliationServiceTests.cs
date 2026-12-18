using Microsoft.Extensions.Logging.Abstractions;
using OpsControl.Application.Common;
using OpsControl.Application.Reconciliation;
using OpsControl.Domain.Common;
using OpsControl.Domain.Importing;
using OpsControl.Domain.Reconciliation;
using OpsControl.Domain.Sources;
using OpsControl.UnitTests.Importing;

namespace OpsControl.UnitTests.Reconciliation;

public class ReconciliationServiceTests
{
    private readonly InMemorySources _sources = new();
    private readonly InMemoryBatches _batches = new();
    private readonly InMemoryReconciliations _reconciliations = new();
    private readonly InMemoryIncidents _incidents = new();
    private readonly CountingUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task ReadsBothBatchesComparesAndSavesOnce()
    {
        var sales = Batch(SourceKind.Sales, ("V-1", "100"), ("V-2", "50.5"));
        var billing = Batch(SourceKind.Billing, ("V-1", "100"));

        var result = await RunAsync(sales, billing);

        Assert.True(result.IsSuccess);
        var found = Assert.Single(result.Value.Discrepancies);
        Assert.Equal(("C2", "V-2", 50.5m), (found.Rule, found.Key, found.SalesAmount));
        Assert.Equal(1, result.Value.MatchedOrders);
        Assert.Single(_reconciliations.Items);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task UnknownBatchIsNotFound() =>
        Assert.Equal("imports.not_found", (await RunAsync(Guid.NewGuid(), Batch(SourceKind.Billing))).Error!.Code);

    [Fact]
    public async Task PendingBatchIsAConflictAndNothingIsSaved()
    {
        var result = await RunAsync(Batch(SourceKind.Sales), Batch(SourceKind.Billing, processed: false));

        Assert.Equal("reconciliations.batch_not_processed", result.Error!.Code);
        Assert.Empty(_reconciliations.Items);
    }

    [Fact]
    public async Task ABatchCannotBeReconciledWithItself()
    {
        var sales = Batch(SourceKind.Sales);

        Assert.Equal("reconciliations.wrong_source", (await RunAsync(sales, sales)).Error!.Code);
    }

    [Fact]
    public async Task EachDifferenceOpensOneIncidentAndReconcilingAgainOpensNone()
    {
        var sales = Batch(SourceKind.Sales, ("V-1", "100"), ("V-2", "50"));
        var billing = Batch(SourceKind.Billing, ("V-1", "90"));

        await RunAsync(sales, billing);
        await RunAsync(sales, billing);

        Assert.Equal(["C2", "C4"], _incidents.Items.Select(i => i.RuleCode).Order());
    }

    [Fact]
    public async Task AClosedIncidentDoesNotHideTheSameProblemIfItComesBack()
    {
        var sales = Batch(SourceKind.Sales, ("V-1", "100"));
        var billing = Batch(SourceKind.Billing);
        await RunAsync(sales, billing);
        var first = Assert.Single(_incidents.Items);
        var ana = new Actor("Ana", UserRole.Analyst);
        first.StartReview(ana, null, DateTimeOffset.UtcNow);
        first.Resolve(ana, "Factura emitida", DateTimeOffset.UtcNow);

        await RunAsync(sales, billing);

        Assert.Equal(2, _incidents.Items.Count);
    }

    private Task<Result<ReconciliationDto>> RunAsync(Guid sales, Guid billing) =>
        new ReconciliationService(_batches, _sources, _reconciliations, _incidents, _unitOfWork, TimeProvider.System, NullLogger<ReconciliationService>.Instance)
            .RunAsync(sales, billing, CancellationToken.None);

    private Guid Batch(SourceKind kind, params (string Key, string Amount)[] rows) => Batch(kind, true, rows);

    private Guid Batch(SourceKind kind, bool processed, params (string Key, string Amount)[] rows)
    {
        var source = DataSource.Create(kind.ToString(), kind.ToString(), kind);
        _sources.Add(source);
        var batch = ImportBatch.Create(source.Id, $"{kind}.csv", new Actor("Ana", UserRole.Analyst));
        if (processed)
            batch.MarkProcessed(rows.Length, 0);
        _batches.Add(batch);
        _batches.Records.AddRange(rows.Select((r, i) =>
            ImportRecord.Create(batch.Id, i + 2, r.Key, new Dictionary<string, string> { ["valor"] = r.Amount })));
        return batch.Id;
    }

    private sealed class InMemoryReconciliations : IReconciliationRepository
    {
        public List<ReconciliationRun> Items { get; } = [];

        public Task<ReconciliationRun?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Items.Find(r => r.Id == id));

        public void Add(ReconciliationRun run) => Items.Add(run);
    }
}

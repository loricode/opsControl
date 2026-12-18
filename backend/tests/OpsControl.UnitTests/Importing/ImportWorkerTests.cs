using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using OpsControl.Application.Common;
using OpsControl.Application.Importing;
using OpsControl.Application.Sources;
using OpsControl.Domain.Common;
using OpsControl.Domain.Importing;
using OpsControl.Domain.Sources;
using OpsControl.Infrastructure.Importing;
using OpsControl.UnitTests.Validation;

namespace OpsControl.UnitTests.Importing;

/// <summary>El servicio en segundo plano con dobles en memoria: se arranca, se le da trabajo y se detiene.</summary>
public sealed class ImportWorkerTests : IAsyncDisposable
{
    private const string ValidSales = "pedido,fecha,cliente,vendedor,valor\nV-1,2026-11-03,X,Ana,10\n";

    private readonly InMemorySources _sources = new();
    private readonly InMemoryBatches _batches = new();
    private readonly InMemoryFileStore _files = new();
    private readonly ImportChannel _channel = new();
    private readonly DataSource _sales = DataSource.Create("VENTAS", "ERP de ventas", SourceKind.Sales);
    private readonly ServiceProvider _provider;
    private readonly ImportWorker _worker;

    public ImportWorkerTests()
    {
        _sources.Add(_sales);
        var services = new ServiceCollection();
        services.AddSingleton<IDataSourceRepository>(_sources);
        services.AddSingleton<IImportBatchRepository>(_batches);
        services.AddSingleton<IFileStore>(_files);
        services.AddSingleton<IUnitOfWork, CountingUnitOfWork>();
        services.AddSingleton<IFileReader, CsvFileReader>();
        services.AddSingleton<IFileReader, ExplodingReader>();
        services.AddSingleton(NullLogger<ImportProcessor>.Instance);
        services.AddScoped(sp => new ImportProcessor(
            sp.GetRequiredService<IImportBatchRepository>(), sp.GetRequiredService<IDataSourceRepository>(),
            sp.GetRequiredService<IFileStore>(), sp.GetServices<IFileReader>(), Rules.Engine(), new InMemoryIncidents(),
            sp.GetRequiredService<IUnitOfWork>(), TimeProvider.System,
            NullLogger<ImportProcessor>.Instance));
        _provider = services.BuildServiceProvider();
        _worker = new ImportWorker(_channel, _provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<ImportWorker>.Instance);
    }

    [Fact]
    public async Task PendingBatchesLeftBeforeARestartAreProcessedOnStart()
    {
        // Estaba en la base como Pendiente, pero la cola en memoria se perdió con el reinicio
        var batch = Pending("ventas.csv", ValidSales);

        await _worker.StartAsync(default);

        await WaitUntilAsync(() => batch.Status != BatchStatus.Pending);
        Assert.Equal(BatchStatus.Processed, batch.Status);
    }

    [Fact]
    public async Task ABatchThatCrashesIsRejectedAndTheQueueKeepsGoing()
    {
        await _worker.StartAsync(default);
        var broken = Pending("roto.boom", "x");
        var next = Pending("ventas.csv", ValidSales);

        await _channel.ScheduleAsync(broken.Id, default);
        await _channel.ScheduleAsync(next.Id, default);

        await WaitUntilAsync(() => next.Status != BatchStatus.Pending);
        Assert.Equal(BatchStatus.Rejected, broken.Status);
        Assert.StartsWith("Error inesperado", broken.RejectionReason, StringComparison.Ordinal);
        Assert.Equal(BatchStatus.Processed, next.Status);
    }

    public async ValueTask DisposeAsync()
    {
        await _worker.StopAsync(default);
        _worker.Dispose();
        await _provider.DisposeAsync();
    }

    private ImportBatch Pending(string fileName, string content)
    {
        var batch = ImportBatch.Create(_sales.Id, fileName, Actor.SystemActor);
        _batches.Add(batch);
        _files.Put(ImportService.StoredName(batch), content);
        return batch;
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++)
            await Task.Delay(50);
        Assert.True(condition(), "El worker no terminó a tiempo.");
    }

    /// <summary>Un error que nadie previó: no es UnreadableFileException, así que llega hasta el worker.</summary>
    private sealed class ExplodingReader : IFileReader
    {
        public IReadOnlyCollection<string> Extensions { get; } = [".boom"];

        public FileTable Read(Stream content) => throw new InvalidOperationException("¡Bum!");
    }
}

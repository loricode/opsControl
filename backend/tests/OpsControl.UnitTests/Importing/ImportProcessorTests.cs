using Microsoft.Extensions.Logging.Abstractions;
using OpsControl.Application.Importing;
using OpsControl.Domain.Common;
using OpsControl.Domain.Importing;
using OpsControl.Domain.Sources;
using OpsControl.Infrastructure.Importing;
using OpsControl.UnitTests.Validation;

namespace OpsControl.UnitTests.Importing;

public class ImportProcessorTests
{
    private readonly InMemorySources _sources = new();
    private readonly InMemoryBatches _batches = new();
    private readonly InMemoryFileStore _files = new();
    private readonly CountingUnitOfWork _unitOfWork = new();
    private readonly InMemoryIncidents _incidents = new();
    private readonly ImportProcessor _processor;
    private readonly DataSource _sales = DataSource.Create("VENTAS", "ERP de ventas", SourceKind.Sales);

    public ImportProcessorTests()
    {
        _sources.Add(_sales);
        _processor = new ImportProcessor(_batches, _sources, _files,
            [new CsvFileReader(), new ExcelFileReader()], Rules.Engine(), _incidents, _unitOfWork, TimeProvider.System, NullLogger<ImportProcessor>.Instance);
    }

    [Fact]
    public async Task ValidFileEndsProcessedWithEveryRowAndItsFileNumber()
    {
        var batch = Pending("ventas.csv", """
            pedido,fecha,cliente,vendedor,valor
            V-1001,2026-11-03,Ferretería El Sol,Ana R.,1250000
            V-1002,2026-11-03,Andina S.A.S.,Luis M.,830000
            """);

        await _processor.ProcessAsync(batch.Id, default);

        Assert.Equal(BatchStatus.Processed, batch.Status);
        Assert.Equal(2, batch.TotalRows);
        // La fila 1 es la cabecera: los números coinciden con los que ve el analista en su hoja
        Assert.Equal([2, 3], _batches.Records.Select(r => r.RowNumber));
        Assert.Equal("V-1001", _batches.Records[0].Key);
        Assert.Equal("Ferretería El Sol", _batches.Records[0].Values["cliente"]);
        Assert.Equal(1, _batches.ProcessedSaves);
        Assert.Empty(_files.Files); // el archivo ya no hace falta
    }

    [Fact]
    public async Task MissingColumnsRejectTheBatchNamingThem()
    {
        var batch = Pending("ventas.csv", "pedido,fecha,vendedor\nV-1001,2026-11-03,Ana R.\n");

        await _processor.ProcessAsync(batch.Id, default);

        Assert.Equal(BatchStatus.Rejected, batch.Status);
        Assert.Equal("Faltan las columnas: cliente, valor.", batch.RejectionReason);
        Assert.Empty(_batches.Records);
    }

    [Fact]
    public async Task FileWithOnlyHeadersIsRejectedAsEmpty()
    {
        var batch = Pending("ventas.csv", "pedido,fecha,cliente,vendedor,valor\n");

        await _processor.ProcessAsync(batch.Id, default);

        Assert.Equal("El archivo no tiene filas de datos.", batch.RejectionReason);
    }

    [Fact]
    public async Task UnreadableFileIsRejectedWithTheReason()
    {
        var batch = Pending("ventas.xlsx", "esto no es un zip");

        await _processor.ProcessAsync(batch.Id, default);

        Assert.Equal(BatchStatus.Rejected, batch.Status);
        Assert.StartsWith("No se pudo leer el archivo", batch.RejectionReason, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MissingStoredFileRejectsInsteadOfFailing()
    {
        var batch = ImportBatch.Create(_sales.Id, "ventas.csv", Actor.SystemActor);
        _batches.Add(batch);

        await _processor.ProcessAsync(batch.Id, default);

        Assert.Equal(BatchStatus.Rejected, batch.Status);
    }

    [Fact]
    public async Task ExtraColumnsAreNotStored()
    {
        var batch = Pending("ventas.csv", "pedido,fecha,cliente,vendedor,valor,notas\nV-1,2026-11-03,X,Ana,10,urgente\n");

        await _processor.ProcessAsync(batch.Id, default);

        Assert.False(_batches.Records[0].Values.ContainsKey("notas"));
    }

    [Fact]
    public async Task ABatchIsNeverProcessedTwice()
    {
        var batch = Pending("ventas.csv", "pedido,fecha,cliente,vendedor,valor\nV-1,2026-11-03,X,Ana,10\n");
        await _processor.ProcessAsync(batch.Id, default);

        // Llega repetido en la cola (por ejemplo, reencolado al arrancar)
        await _processor.ProcessAsync(batch.Id, default);

        Assert.Single(_batches.Records);
        Assert.Equal(1, _batches.ProcessedSaves);
    }

    [Fact]
    public async Task NovemberSalesHaveOneIssuePerRuleAndFiveInvalidRows()
    {
        EnableAllRules();
        var batch = Pending("ventas.csv", File.ReadAllText(Sample("ventas_noviembre.csv")));

        await _processor.ProcessAsync(batch.Id, default);

        Assert.Equal(BatchStatus.Processed, batch.Status);
        Assert.Equal((12, 5, 7), (batch.TotalRows, batch.InvalidRows, batch.ValidRows));
        Assert.Equal(["R1", "R2", "R3", "R4", "R5"], _batches.Issues.Select(i => i.RuleCode).Order());
        // R4 marca la repetición (fila 4), no el original (fila 3): V-1002 sigue entrando a la conciliación
        Assert.Equal(4, _batches.Issues.Single(i => i.RuleCode == "R4").RowNumber);
    }

    [Fact]
    public async Task ARuleDisabledInTheSourceFindsNothing()
    {
        EnableAllRules();
        _sales.Rules.Single(r => r.Code == "R5").Disable();
        var batch = Pending("ventas.csv", "pedido,fecha,cliente,vendedor,valor\nV-1,2027-01-15,X,Ana,10\n");

        await _processor.ProcessAsync(batch.Id, default);

        Assert.Empty(_batches.Issues);
        Assert.Equal(0, batch.InvalidRows);
    }

    [Fact]
    public async Task RejectIsTheLastResortForAPendingBatch()
    {
        var batch = Pending("ventas.csv", "x");

        await _processor.RejectAsync(batch.Id, "Error inesperado.", default);

        Assert.Equal(BatchStatus.Rejected, batch.Status);
        Assert.Equal("Error inesperado.", batch.RejectionReason);
    }

    private ImportBatch Pending(string fileName, string content)
    {
        var batch = ImportBatch.Create(_sales.Id, fileName, Actor.SystemActor);
        // En la base lo rellena SaveChanges al subirlo; R5 compara las fechas con este día
        batch.CreatedAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        _batches.Add(batch);
        _files.Put(ImportService.StoredName(batch), content);
        return batch;
    }

    private void EnableAllRules()
    {
        foreach (var rule in Rules.Engine().Rules)
            _sales.AddRule(rule.Code, rule.Description);
    }

    // Los archivos de database/samples: los mismos que se usan en el video y en las pruebas de integración
    private static string Sample(string name)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "database", "samples")))
            dir = dir.Parent;
        return Path.Combine(dir?.FullName ?? throw new DirectoryNotFoundException("database/samples"), "database", "samples", name);
    }
}

using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using OpsControl.Application.Common;
using OpsControl.Application.Importing;
using OpsControl.Domain.Common;
using OpsControl.Domain.Importing;
using OpsControl.Domain.Sources;
using OpsControl.Infrastructure.Importing;

namespace OpsControl.UnitTests.Importing;

public class ImportServiceTests
{
    private static readonly Actor Analyst = new("Ana", UserRole.Analyst);

    private readonly InMemorySources _sources = new();
    private readonly InMemoryBatches _batches = new();
    private readonly InMemoryFileStore _files = new();
    private readonly RecordingScheduler _scheduler = new();
    private readonly CountingUnitOfWork _unitOfWork = new();
    private readonly ImportService _service;
    private readonly DataSource _sales = DataSource.Create("VENTAS", "ERP de ventas", SourceKind.Sales);

    public ImportServiceTests()
    {
        _sources.Add(_sales);
        _service = new ImportService(_sources, _batches, _files, _scheduler,
            [new CsvFileReader(), new ExcelFileReader()], _unitOfWork, NullLogger<ImportService>.Instance);
    }

    [Fact]
    public async Task UploadCreatesAPendingBatchKeepsTheFileAndSchedulesIt()
    {
        var result = await UploadAsync("ventas.csv", "pedido,fecha\nV-1,2026-11-03\n");

        Assert.True(result.IsSuccess);
        Assert.Equal(BatchStatus.Pending, result.Value.Status);
        Assert.Equal("Ana", result.Value.UploadedBy);
        Assert.Equal(1, _unitOfWork.SaveCount);
        Assert.Equal([result.Value.Id], _scheduler.Scheduled);
        // Guardado con el id del lote, no con el nombre que puso el usuario
        Assert.Equal([$"{result.Value.Id}.csv"], _files.Files.Keys);
    }

    [Fact]
    public async Task EmptyFileIsRejectedBeforeCreatingTheBatch()
    {
        var result = await UploadAsync("ventas.csv", "");

        Assert.Equal("imports.empty_file", result.Error!.Code);
        Assert.Empty(_batches.Items);
        Assert.Empty(_files.Files);
    }

    [Fact]
    public async Task FileOverTheLimitIsRejected()
    {
        using var content = new MemoryStream([1]);
        var result = await _service.UploadAsync(
            new UploadFileCommand(_sales.Id, "ventas.csv", ImportLimits.MaxFileBytes + 1, content), Analyst, default);

        Assert.Equal("imports.file_too_large", result.Error!.Code);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public async Task UnsupportedFormatListsTheAcceptedOnes()
    {
        var result = await UploadAsync("ventas.pdf", "%PDF");

        Assert.Equal("imports.unsupported_format", result.Error!.Code);
        Assert.Contains(".csv, .xlsx", result.Error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnknownSourceIsNotFound()
    {
        using var content = new MemoryStream("x"u8.ToArray());
        var result = await _service.UploadAsync(new UploadFileCommand(Guid.NewGuid(), "ventas.csv", 1, content), Analyst, default);

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task InactiveSourceDoesNotReceiveFiles()
    {
        _sales.Deactivate();

        var result = await UploadAsync("ventas.csv", "pedido\nV-1\n");

        Assert.Equal("sources.inactive", result.Error!.Code);
        Assert.Empty(_scheduler.Scheduled);
    }

    private async Task<Result<ImportBatchDto>> UploadAsync(string fileName, string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        using var content = new MemoryStream(bytes);
        return await _service.UploadAsync(new UploadFileCommand(_sales.Id, fileName, bytes.Length, content), Analyst, default);
    }
}

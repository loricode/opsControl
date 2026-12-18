using OpsControl.Domain.Common;
using OpsControl.Domain.Importing;

namespace OpsControl.UnitTests.Domain;

public class ImportBatchTests
{
    private static readonly Actor Ana = new("Ana", UserRole.Analyst);

    [Fact]
    public void NewBatchIsPending()
    {
        // HU-01: al subir el archivo el lote nace Pendiente
        var batch = ImportBatch.Create(Guid.CreateVersion7(), "ventas_noviembre.csv", Ana);

        Assert.Equal(BatchStatus.Pending, batch.Status);
        Assert.Equal("Ana", batch.UploadedBy);
    }

    [Fact]
    public void ProcessedBatchKnowsItsValidRows()
    {
        var batch = ImportBatch.Create(Guid.CreateVersion7(), "ventas_noviembre.csv", Ana);

        batch.MarkProcessed(totalRows: 12, invalidRows: 5);

        Assert.Equal(BatchStatus.Processed, batch.Status);
        Assert.Equal(7, batch.ValidRows);
    }

    [Fact]
    public void MoreInvalidRowsThanTotalIsRejected()
    {
        var batch = ImportBatch.Create(Guid.CreateVersion7(), "ventas_noviembre.csv", Ana);

        Assert.Throws<DomainException>(() => batch.MarkProcessed(totalRows: 3, invalidRows: 4));
    }

    [Fact]
    public void ProcessedBatchCannotBeRejectedLater()
    {
        var batch = ImportBatch.Create(Guid.CreateVersion7(), "ventas_noviembre.csv", Ana);
        batch.MarkProcessed(12, 5);

        Assert.Throws<DomainException>(() => batch.Reject("Columnas distintas"));
    }

    [Fact]
    public void RejectedBatchKeepsTheReason()
    {
        var batch = ImportBatch.Create(Guid.CreateVersion7(), "vacio.csv", Ana);

        batch.Reject("El archivo está vacío");

        Assert.Equal(BatchStatus.Rejected, batch.Status);
        Assert.Equal("El archivo está vacío", batch.RejectionReason);
    }

    [Fact]
    public void ValidationIssueMarksItsRecordWithErrors()
    {
        // C5: la fila con errores queda marcada y no entra a la conciliación
        var record = ImportRecord.Create(Guid.CreateVersion7(), 5, "V-1004", new Dictionary<string, string> { ["fecha"] = "2026-02-31" });

        var issue = ValidationIssue.For(record, "R2", "fecha", "2026-02-31", "La fecha no existe");

        Assert.True(record.HasErrors);
        Assert.Equal(5, issue.RowNumber);
        Assert.Equal(record.Id, issue.ImportRecordId);
    }
}

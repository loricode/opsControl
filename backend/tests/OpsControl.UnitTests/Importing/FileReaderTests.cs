using System.Text;
using ClosedXML.Excel;
using OpsControl.Application.Importing;
using OpsControl.Infrastructure.Importing;

namespace OpsControl.UnitTests.Importing;

public class CsvFileReaderTests
{
    private readonly CsvFileReader _reader = new();

    [Fact]
    public void HeadersAreNormalizedAndRowsKeepTheirFileNumber()
    {
        var table = Read(" Pedido ,FECHA\nV-1,2026-11-03\nV-2,2026-11-04\n");

        Assert.Equal(["pedido", "fecha"], table.Headers);
        Assert.Equal([2, 3], table.Rows.Select(r => r.Number));
        Assert.Equal("2026-11-04", table.Rows[1].Values["fecha"]);
    }

    [Fact]
    public void SemicolonFromSpanishExcelIsDetected()
    {
        var table = Read("pedido;valor\nV-1;1250000,50\n");

        Assert.Equal("1250000,50", table.Rows[0].Values["valor"]);
    }

    [Fact]
    public void QuotedCommaStaysInsideTheField()
    {
        var table = Read("pedido,cliente\nV-1,\"Andina, S.A.S.\"\n");

        Assert.Equal("Andina, S.A.S.", table.Rows[0].Values["cliente"]);
    }

    [Fact]
    public void ShortRowIsMissingDataNotABrokenFile()
    {
        var table = Read("pedido,fecha,cliente\nV-1,2026-11-03\n");

        Assert.Equal(string.Empty, table.Rows[0].Values["cliente"]);
    }

    [Fact]
    public void Utf8BomDoesNotEndUpInTheFirstHeader()
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes("pedido\nV-1\n")).ToArray();
        using var content = new MemoryStream(bytes);

        Assert.Equal("pedido", _reader.Read(content).Headers[0]);
    }

    [Fact]
    public void RepeatedHeaderMakesTheFileUnreadable()
    {
        var error = Assert.Throws<UnreadableFileException>(() => Read("pedido,Pedido\nV-1,V-1\n"));
        Assert.Contains("pedido", error.Message, StringComparison.Ordinal);
    }

    private FileTable Read(string text)
    {
        using var content = new MemoryStream(Encoding.UTF8.GetBytes(text));
        return _reader.Read(content);
    }
}

public class ExcelFileReaderTests
{
    private readonly ExcelFileReader _reader = new();

    [Fact]
    public void TypedCellsBecomeTheSameTextAsInTheCsv()
    {
        using var content = Workbook(sheet =>
        {
            sheet.Cell(1, 1).Value = "Pedido";
            sheet.Cell(1, 2).Value = "Fecha";
            sheet.Cell(1, 3).Value = "Valor";
            sheet.Cell(2, 1).Value = "V-1007";
            sheet.Cell(2, 2).Value = new DateTime(2026, 11, 5);
            sheet.Cell(2, 2).Style.DateFormat.Format = "dd/mm/yyyy";   // así lo ve el usuario…
            sheet.Cell(2, 3).Value = 1500000.40m;
            sheet.Cell(2, 3).Style.NumberFormat.Format = "#,##0.00";
        });

        var row = _reader.Read(content).Rows.Single();

        // …pero llega igual que en un CSV, sin depender de la cultura del servidor
        Assert.Equal("2026-11-05", row.Values["fecha"]);
        Assert.Equal("1500000.4", row.Values["valor"]);
        Assert.Equal(2, row.Number);
    }

    [Fact]
    public void BlankRowsAreSkippedButNumbersStayTheSheetRows()
    {
        using var content = Workbook(sheet =>
        {
            sheet.Cell(1, 1).Value = "pedido";
            sheet.Cell(2, 1).Value = "V-1";
            sheet.Cell(4, 1).Value = "V-2";
        });

        Assert.Equal([2, 4], _reader.Read(content).Rows.Select(r => r.Number));
    }

    [Fact]
    public void AFileThatIsNotAnExcelIsUnreadable()
    {
        using var content = new MemoryStream("pedido,fecha"u8.ToArray());

        Assert.Throws<UnreadableFileException>(() => _reader.Read(content));
    }

    [Fact]
    public void AnEmptySheetIsUnreadable()
    {
        using var content = Workbook(_ => { });

        Assert.Throws<UnreadableFileException>(() => _reader.Read(content));
    }

    private static MemoryStream Workbook(Action<IXLWorksheet> fill)
    {
        using var workbook = new XLWorkbook();
        fill(workbook.AddWorksheet("Hoja1"));
        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }
}

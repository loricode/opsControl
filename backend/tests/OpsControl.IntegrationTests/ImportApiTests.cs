using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OpsControl.IntegrationTests;

/// <summary>HU-01 de punta a punta: HTTP, disco, la cola, el servicio en segundo plano y PostgreSQL.</summary>
public sealed class ImportApiTests(ApiFactory factory) : ApiTestBase(factory)
{
    private const string Url = "/api/imports";

    [Fact]
    public async Task SalesCsvIsAcceptedAtOnceAndEndsProcessed()
    {
        var sourceId = await CreateSourceAsync("VENTAS", "Sales");

        using var response = await UploadAsync(sourceId, Sample("ventas_noviembre.csv"), "ventas_noviembre.csv");

        // 202: el lote existe, pero nadie esperó a que se procesara
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal("Pending", (await ReadJsonAsync(response)).GetProperty("status").GetString());

        var batch = await WaitUntilFinishedAsync(response.Headers.Location!);
        Assert.Equal("Processed", batch.GetProperty("status").GetString());
        Assert.Equal(12, batch.GetProperty("totalRows").GetInt32());
        // Las cinco filas con error de docs/requisitos.md, una por regla
        Assert.Equal(5, batch.GetProperty("invalidRows").GetInt32());
    }

    [Fact]
    public async Task IssuesListEachErrorWithRowColumnValueAndRule()
    {
        var sourceId = await CreateSourceAsync("VENTAS", "Sales");
        using var response = await UploadAsync(sourceId, Sample("ventas_noviembre.csv"), "ventas_noviembre.csv");
        await WaitUntilFinishedAsync(response.Headers.Location!);

        var issues = await Client.GetFromJsonAsync<JsonElement>($"{response.Headers.Location}/issues");

        Assert.Equal(5, issues.GetProperty("total").GetInt32());
        foreach (var rule in new[] { "R1", "R2", "R3", "R4", "R5" })
            Assert.Equal(1, issues.GetProperty("byRule").GetProperty(rule).GetInt32());

        var items = issues.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal([4, 5, 6, 7, 11], items.Select(i => i.GetProperty("rowNumber").GetInt32()));
        var r2 = items.Single(i => i.GetProperty("ruleCode").GetString() == "R2");
        Assert.Equal(("fecha", "2026-02-31"), (r2.GetProperty("column").GetString(), r2.GetProperty("value").GetString()));
    }

    [Fact]
    public async Task IssuesOfAnUnknownBatchAre404()
    {
        using var response = await Client.GetAsync($"{Url}/{Guid.NewGuid()}/issues");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task TenThousandRowsFindTheirTwoHundredErrors()
    {
        var sourceId = await CreateSourceAsync("VENTAS", "Sales");

        using var response = await UploadAsync(sourceId, Sample("ventas_10000.csv"), "ventas_10000.csv");

        var batch = await WaitUntilFinishedAsync(response.Headers.Location!, TimeSpan.FromSeconds(60));
        Assert.Equal("Processed", batch.GetProperty("status").GetString());
        Assert.Equal((10_000, 200), (batch.GetProperty("totalRows").GetInt32(), batch.GetProperty("invalidRows").GetInt32()));
        var issues = await Client.GetFromJsonAsync<JsonElement>($"{response.Headers.Location}/issues");
        Assert.All(issues.GetProperty("byRule").EnumerateObject(), rule => Assert.Equal(40, rule.Value.GetInt32()));
    }

    [Fact]
    public async Task BillingExcelEndsProcessedLikeTheCsv()
    {
        var sourceId = await CreateSourceAsync("FACTURAS", "Billing");

        using var response = await UploadAsync(sourceId, Sample("facturacion_noviembre.xlsx"), "facturacion_noviembre.xlsx");

        var batch = await WaitUntilFinishedAsync(response.Headers.Location!);
        Assert.Equal("Processed", batch.GetProperty("status").GetString());
        Assert.Equal(11, batch.GetProperty("totalRows").GetInt32());
        // Las diferencias de facturación son de conciliación (módulo 05), no de validación
        Assert.Equal(0, batch.GetProperty("invalidRows").GetInt32());
    }

    [Fact]
    public async Task BillingFileInASalesSourceIsRejectedNamingTheMissingColumns()
    {
        var sourceId = await CreateSourceAsync("VENTAS", "Sales");

        using var response = await UploadAsync(sourceId, Sample("facturacion_noviembre.csv"), "facturacion_noviembre.csv");

        var batch = await WaitUntilFinishedAsync(response.Headers.Location!);
        Assert.Equal("Rejected", batch.GetProperty("status").GetString());
        Assert.Equal("Faltan las columnas: cliente, vendedor.", batch.GetProperty("rejectionReason").GetString());
    }

    [Fact]
    public async Task EmptyFileIs400AndNoBatchIsCreated()
    {
        var sourceId = await CreateSourceAsync("VENTAS", "Sales");

        using var response = await UploadAsync(sourceId, [], "ventas.csv");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("imports.empty_file", (await ReadJsonAsync(response)).GetProperty("code").GetString());
        Assert.Equal(0, (await Client.GetFromJsonAsync<JsonElement>(Url)).GetArrayLength());
    }

    [Fact]
    public async Task UploadWithoutFileIs400NotServerError()
    {
        using var form = new MultipartFormDataContent { { new StringContent(Guid.NewGuid().ToString()), "dataSourceId" } };

        using var response = await Client.PostAsync(Url, form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UnknownSourceIs404()
    {
        using var response = await UploadAsync(Guid.NewGuid(), Sample("ventas_noviembre.csv"), "ventas_noviembre.csv");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

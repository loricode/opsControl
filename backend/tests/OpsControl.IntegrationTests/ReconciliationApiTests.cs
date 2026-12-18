using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OpsControl.IntegrationTests;

/// <summary>HU-03 de punta a punta, con los mismos archivos de noviembre que describe docs/requisitos.md.</summary>
public sealed class ReconciliationApiTests(ApiFactory factory) : ApiTestBase(factory)
{
    private const string Url = "/api/reconciliations";

    [Fact]
    public async Task NovemberFilesGiveOneDifferenceOfEachKind()
    {
        var sales = await ImportAsync("VENTAS", "Sales", "ventas_noviembre.csv");
        var billing = await ImportAsync("FACTURAS", "Billing", "facturacion_noviembre.xlsx");

        using var response = await Client.PostAsJsonAsync(Url, new { salesBatchId = sales, billingBatchId = billing });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        // Se comprueba lo que quedó en la base, no lo que respondió el POST
        var run = await Client.GetFromJsonAsync<JsonElement>(response.Headers.Location);
        Assert.Equal((5, 4, 3), (run.GetProperty("matchedOrders").GetInt32(), run.GetProperty("excludedOrders").GetInt32(), run.GetProperty("totalDiscrepancies").GetInt32()));
        Assert.Equal(
            [("C2", "V-1008", 78_000m, null), ("C3", "V-1099", null, 120_000m), ("C4", "V-1006", 2_100_000m, 2_000_000m)],
            run.GetProperty("discrepancies").EnumerateArray().Select(d => (
                d.GetProperty("rule").GetString(), d.GetProperty("key").GetString(),
                Amount(d, "salesAmount"), Amount(d, "billingAmount"))));
    }

    [Fact]
    public async Task SwappedBatchesAre400()
    {
        var sales = await ImportAsync("VENTAS", "Sales", "ventas_noviembre.csv");
        var billing = await ImportAsync("FACTURAS", "Billing", "facturacion_noviembre.csv");

        using var response = await Client.PostAsJsonAsync(Url, new { salesBatchId = billing, billingBatchId = sales });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("reconciliations.wrong_source", (await ReadJsonAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task UnknownReconciliationIs404()
    {
        using var response = await Client.GetAsync($"{Url}/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static decimal? Amount(JsonElement discrepancy, string name) =>
        discrepancy.GetProperty(name) is { ValueKind: JsonValueKind.Number } value ? value.GetDecimal() : null;
}

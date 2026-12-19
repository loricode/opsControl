using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OpsControl.IntegrationTests;

/// <summary>La bandeja: filtros, búsqueda, orden y páginas, contra un PostgreSQL de verdad (ILIKE y trigramas son de PostgreSQL).</summary>
public sealed class IncidentSearchApiTests(ApiFactory factory) : ApiTestBase(factory)
{
    private const string Url = "/api/incidents";

    [Fact]
    public async Task FiltersCombineWithAnd()
    {
        await ReconcileNovemberAsync();

        var page = await SearchAsync("?status=Open&priority=High");

        Assert.Equal(2, page.GetProperty("total").GetInt32());
        Assert.Equal(["C4", "C3"], Items(page).Select(i => i.GetProperty("ruleCode").GetString()));
    }

    [Fact]
    public async Task SearchLooksInsideTheTitleIgnoringCase()
    {
        await ReconcileNovemberAsync();

        var page = await SearchAsync("?search=COLUMNA%20cliente");

        var only = Assert.Single(Items(page));
        Assert.Equal("V-1003 · La columna cliente es obligatoria.", only.GetProperty("title").GetString());
    }

    [Fact]
    public async Task APercentSignIsTextNotAWildcard()
    {
        await ReconcileNovemberAsync();

        // Sin escapar, "%" sería "cualquier cosa" y devolvería las 8
        var page = await SearchAsync("?search=%25");

        Assert.Equal(0, page.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task PagesCoverEveryIncidentOnceAndInTheSameOrder()
    {
        // 200 incidencias, casi todas creadas en el mismo instante y con la misma prioridad: el peor caso para paginar
        await ImportAsync("VENTAS", "Sales", "ventas_10000.csv");

        List<string> seen = [];
        for (var number = 1; number <= 7; number++)
        {
            var page = await SearchAsync($"?pageSize=30&page={number}");
            Assert.Equal(200, page.GetProperty("total").GetInt32());
            seen.AddRange(Items(page).Select(i => i.GetProperty("id").GetString()!));
        }

        Assert.Equal(200, seen.Count);
        Assert.Equal(200, seen.Distinct().Count()); // ninguna se repite ni se pierde entre páginas
        // Y pedir la misma página otra vez devuelve las mismas filas, en el mismo orden
        var again = Items(await SearchAsync("?pageSize=30&page=4")).Select(i => i.GetProperty("id").GetString()!);
        Assert.Equal(seen.Skip(90).Take(30), again);
    }

    [Fact]
    public async Task SortsByReferenceDescending()
    {
        await ReconcileNovemberAsync();

        var page = await SearchAsync("?sort=Reference&desc=true&pageSize=3");

        Assert.Equal(["V-1099", "V-1009", "V-1008"], Items(page).Select(i => i.GetProperty("reference").GetString()));
    }

    [Theory]
    [InlineData("?pageSize=500", "PageSize")]
    [InlineData("?page=0", "Page")]
    public async Task OutOfRangePagingIsA400WithTheField(string query, string field)
    {
        using var response = await Client.GetAsync(new Uri(Url + query, UriKind.Relative));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await ReadJsonAsync(response)).GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task AnUnknownStatusIsA400NotAnEmptyPage()
    {
        using var response = await Client.GetAsync(new Uri($"{Url}?status=Lost", UriKind.Relative));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<JsonElement> SearchAsync(string query) => await Client.GetFromJsonAsync<JsonElement>(Url + query);

    private static List<JsonElement> Items(JsonElement page) => [.. page.GetProperty("items").EnumerateArray()];

    private async Task ReconcileNovemberAsync()
    {
        var sales = await ImportAsync("VENTAS", "Sales", "ventas_noviembre.csv");
        var billing = await ImportAsync("FACTURAS", "Billing", "facturacion_noviembre.csv");
        using var response = await Client.PostAsJsonAsync("/api/reconciliations", new { salesBatchId = sales, billingBatchId = billing });
        response.EnsureSuccessStatusCode();
    }
}

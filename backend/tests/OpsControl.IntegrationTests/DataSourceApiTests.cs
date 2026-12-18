using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OpsControl.IntegrationTests;

public sealed class DataSourceApiTests(ApiFactory factory) : ApiTestBase(factory)
{
    private const string Url = "/api/data-sources";

    private static object NewSource(string code = "ventas") => new { code, name = "ERP de ventas", kind = "Sales" };

    [Fact]
    public async Task CreateReturns201AndTheSourceCanBeReadBack()
    {
        using var created = await Client.PostAsJsonAsync(Url, NewSource());

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var source = await created.Content.ReadFromJsonAsync<SourceResponse>();
        Assert.Equal("VENTAS", source!.Code);

        // La URL de Location funciona de verdad: la fila quedó guardada en PostgreSQL
        var readBack = await Client.GetFromJsonAsync<SourceResponse>(created.Headers.Location);
        Assert.Equal(source.Id, readBack!.Id);
    }

    [Fact]
    public async Task DuplicateCodeReturns409WithStableCode()
    {
        using var first = await Client.PostAsJsonAsync(Url, NewSource("VENTAS"));

        using var second = await Client.PostAsJsonAsync(Url, NewSource("ventas"));

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("application/problem+json", second.Content.Headers.ContentType?.MediaType);
        var problem = await ReadJsonAsync(second);
        Assert.Equal("sources.code_taken", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task ConcurrentCreatesWithTheSameCodeNeverReturn500()
    {
        // Cincuenta peticiones a la vez: todas pasan la comprobación "¿existe?" antes de que la primera guarde.
        // El índice único de PostgreSQL es la última defensa; la API debe responder 409, no 500.
        var responses = await Task.WhenAll(Enumerable.Range(0, 50).Select(_ => Client.PostAsJsonAsync(Url, NewSource())));
        var statuses = responses.Select(r => r.StatusCode).ToList();
        // No basta con el 409: debe ser el mismo error de negocio que la comprobación normal, con su código estable
        var conflictCodes = await Task.WhenAll(responses.Where(r => r.StatusCode == HttpStatusCode.Conflict)
            .Select(async r => (await ReadJsonAsync(r)).GetProperty("code").GetString()));
        foreach (var response in responses) response.Dispose();

        Assert.Single(statuses, HttpStatusCode.Created);
        Assert.All(statuses.Where(s => s != HttpStatusCode.Created), s => Assert.Equal(HttpStatusCode.Conflict, s));
        Assert.All(conflictCodes, code => Assert.Equal("sources.code_taken", code));
    }

    [Fact]
    public async Task InvalidBodyReturns400WithErrorsPerField()
    {
        using var response = await Client.PostAsJsonAsync(Url, new { code = "ven tas", name = "ER" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await ReadJsonAsync(response)).GetProperty("errors");
        Assert.True(errors.TryGetProperty("Code", out _));
        Assert.True(errors.TryGetProperty("Name", out _));
        Assert.True(errors.TryGetProperty("Kind", out _));
    }

    [Fact]
    public async Task UnknownKindReturns400NotServerError()
    {
        using var response = await Client.PostAsJsonAsync(Url, new { code = "INV", name = "Inventario", kind = "Inventory" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UnknownIdReturns404()
    {
        using var response = await Client.GetAsync($"{Url}/{Guid.CreateVersion7()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("sources.not_found", (await ReadJsonAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task UpdateRenamesAndDeactivates()
    {
        using var created = await Client.PostAsJsonAsync(Url, NewSource());
        var source = await created.Content.ReadFromJsonAsync<SourceResponse>();

        using var updated = await Client.PutAsJsonAsync($"{Url}/{source!.Id}", new { name = "ERP comercial", isActive = false });

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var list = await Client.GetFromJsonAsync<List<SourceResponse>>(Url);
        var only = Assert.Single(list!);
        Assert.Equal("ERP comercial", only.Name);
        Assert.False(only.IsActive);
    }

    private sealed record SourceResponse(Guid Id, string Code, string Name, string Kind, bool IsActive);
}

using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace OpsControl.IntegrationTests;

/// <summary>El frontend genera sus tipos desde este documento: si el contrato es impreciso, sus tipos también.</summary>
public sealed class OpenApiTests(ApiFactory factory) : ApiTestBase(factory)
{
    private readonly ApiFactory _factory = factory;

    [Fact]
    public async Task NumbersAreOnlyNumbersInTheContract()
    {
        var schemas = await ReadSchemasAsync();

        var totalRows = schemas.GetProperty("ImportBatchDto").GetProperty("properties").GetProperty("totalRows");
        Assert.Equal("\"integer\"", totalRows.GetProperty("type").GetRawText());
    }

    [Fact]
    public async Task SystemInfoHasANameAndNoNulls()
    {
        var schemas = await ReadSchemasAsync();

        var version = schemas.GetProperty("SystemInfo").GetProperty("properties").GetProperty("version");
        Assert.Equal("\"string\"", version.GetProperty("type").GetRawText());
    }

    [Fact]
    public async Task TheInboxQueryStringIsCamelCaseLikeTheJson()
    {
        var document = await ReadDocumentAsync();

        var names = document.GetProperty("paths").GetProperty("/api/incidents").GetProperty("get").GetProperty("parameters")
            .EnumerateArray().Select(p => p.GetProperty("name").GetString());
        Assert.Equal(["status", "priority", "rule", "assignedTo", "search", "page", "pageSize", "sort", "desc"], names);
    }

    private async Task<JsonElement> ReadSchemasAsync() =>
        (await ReadDocumentAsync()).GetProperty("components").GetProperty("schemas");

    // El documento solo se publica en desarrollo
    private async Task<JsonElement> ReadDocumentAsync()
    {
        await using var development = _factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using var client = development.CreateClient();
        return await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
    }
}

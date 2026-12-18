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

    // El documento solo se publica en desarrollo
    private async Task<JsonElement> ReadSchemasAsync()
    {
        await using var development = _factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using var client = development.CreateClient();
        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        return document.GetProperty("components").GetProperty("schemas");
    }
}

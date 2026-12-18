using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace OpsControl.IntegrationTests;

/// <summary>Base de las pruebas de la API: un cliente HTTP nuevo y la base de datos vacía antes de cada prueba.</summary>
[Collection(ApiTestGroup.Name)]
public abstract class ApiTestBase(ApiFactory factory) : IAsyncLifetime
{
    protected HttpClient Client { get; } = factory.CreateClient();

    protected static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    public Task InitializeAsync() => factory.ResetDatabaseAsync();

    public Task DisposeAsync()
    {
        Client.Dispose();
        return Task.CompletedTask;
    }

    protected async Task<Guid> CreateSourceAsync(string code, string kind)
    {
        using var created = await Client.PostAsJsonAsync("/api/data-sources", new { code, name = $"Fuente {code}", kind });
        return (await ReadJsonAsync(created)).GetProperty("id").GetGuid();
    }

    /// <summary>Crea la fuente, sube el archivo de ejemplo y espera a que termine. Devuelve el lote.</summary>
    protected async Task<Guid> ImportAsync(string code, string kind, string file)
    {
        var sourceId = await CreateSourceAsync(code, kind);
        using var response = await UploadAsync(sourceId, Sample(file), file);
        return (await WaitUntilFinishedAsync(response.Headers.Location!)).GetProperty("id").GetGuid();
    }

    protected async Task<HttpResponseMessage> UploadAsync(Guid sourceId, byte[] bytes, string fileName)
    {
        using var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        using var form = new MultipartFormDataContent
        {
            { new StringContent(sourceId.ToString()), "dataSourceId" },
            { file, "file", fileName },
        };
        return await Client.PostAsync("/api/imports", form);
    }

    /// <summary>El procesamiento es asíncrono: se pregunta hasta que el lote deja de estar Pendiente, con tope.</summary>
    protected async Task<JsonElement> WaitUntilFinishedAsync(Uri location, TimeSpan? timeout = null)
    {
        var limit = timeout ?? TimeSpan.FromSeconds(15);
        var deadline = DateTime.UtcNow + limit;
        while (true)
        {
            var batch = await Client.GetFromJsonAsync<JsonElement>(location);
            if (batch.GetProperty("status").GetString() != "Pending")
                return batch;
            Assert.True(DateTime.UtcNow < deadline, $"El lote sigue Pendiente después de {limit.TotalSeconds} s.");
            await Task.Delay(100);
        }
    }

    /// <summary>Los mismos archivos de database/samples que usa el curso: busca la carpeta subiendo desde bin/.</summary>
    protected static byte[] Sample(string name)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "database", "samples")))
            dir = dir.Parent;
        return File.ReadAllBytes(Path.Combine(dir?.FullName ?? throw new DirectoryNotFoundException("database/samples"), "database", "samples", name));
    }
}

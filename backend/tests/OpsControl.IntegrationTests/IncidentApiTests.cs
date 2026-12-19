using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpsControl.Application.Common;
using OpsControl.Domain.Common;
using OpsControl.Infrastructure.Persistence;

namespace OpsControl.IntegrationTests;

/// <summary>HU-04 y HU-05 de punta a punta: del archivo a la incidencia, y de la incidencia a su cierre.</summary>
public sealed class IncidentApiTests(ApiFactory factory) : ApiTestBase(factory)
{
    private const string Url = "/api/incidents";
    private readonly ApiFactory _factory = factory;

    [Fact]
    public async Task NovemberFilesOpenEightIncidentsMostUrgentFirst()
    {
        await ReconcileNovemberAsync();

        var all = await ListAsync();

        Assert.Equal(["C4", "C3", "R1", "R2", "R3", "R5", "C2", "R4"], all.Select(i => Text(i, "ruleCode")));
        Assert.All(all, i => Assert.Equal("Open", Text(i, "status")));
    }

    [Fact]
    public async Task ReconcilingAgainDoesNotDuplicateIncidents()
    {
        var (sales, billing) = await ReconcileNovemberAsync();

        using var again = await Client.PostAsJsonAsync("/api/reconciliations", new { salesBatchId = sales, billingBatchId = billing });

        Assert.Equal(HttpStatusCode.Created, again.StatusCode);
        Assert.Equal(8, (await ListAsync()).Count);
    }

    [Fact]
    public async Task AnIncidentKeepsItsHistoryFromOpenToResolved()
    {
        var id = await OpenIncidentAsync("R2");
        await ActAsync(id, "assign", new { analyst = "Ana" }, "Luis", "Supervisor", HttpStatusCode.OK);
        await ActAsync(id, "review", new { comment = "Pido la fecha a ventas" }, "Ana", "Analyst", HttpStatusCode.OK);
        await ActAsync(id, "resolve", new { comment = "Fecha corregida en el ERP" }, "Ana", "Analyst", HttpStatusCode.OK);

        var detail = await Client.GetFromJsonAsync<JsonElement>($"{Url}/{id}");

        Assert.Equal("Resolved", Text(detail.GetProperty("incident"), "status"));
        Assert.Equal(
            [("Abierta", "Sistema"), ("Asignada a Ana", "Luis"), ("En revisión", "Ana"), ("Resuelta", "Ana")],
            detail.GetProperty("history").EnumerateArray().Select(e => (Text(e, "description"), Text(e, "actorName"))));
    }

    [Fact]
    public async Task InvalidActionsAreRejectedAndLeaveNoTrace()
    {
        var id = await OpenIncidentAsync("R2");

        var skipped = await ActAsync(id, "resolve", new { comment = "Lista" }, "Ana", "Analyst", HttpStatusCode.Conflict);
        Assert.Equal("Una incidencia Abierta no puede pasar a Resuelta.", Text(skipped, "detail"));
        await ActAsync(id, "assign", new { analyst = "Ana" }, "Ana", "Analyst", HttpStatusCode.Forbidden);
        await ActAsync(id, "resolve", new { comment = "   " }, "Ana", "Analyst", HttpStatusCode.BadRequest);

        var detail = await Client.GetFromJsonAsync<JsonElement>($"{Url}/{id}");
        Assert.Equal(1, detail.GetProperty("history").GetArrayLength());
    }

    [Fact]
    public async Task WhoSavesSecondWithAStaleCopyLoses()
    {
        var id = await OpenIncidentAsync("R2");
        await ActAsync(id, "review", new { comment = (string?)null }, "Ana", "Analyst", HttpStatusCode.OK);
        // Dos peticiones que leyeron la misma incidencia antes de que ninguna guardara
        await using var first = _factory.Services.CreateAsyncScope();
        await using var second = _factory.Services.CreateAsyncScope();
        var (dbA, dbB) = (first.ServiceProvider.GetRequiredService<OpsControlDbContext>(), second.ServiceProvider.GetRequiredService<OpsControlDbContext>());
        var copyA = await dbA.Incidents.SingleAsync(i => i.Id == id);
        var copyB = await dbB.Incidents.SingleAsync(i => i.Id == id);

        copyA.Resolve(new Actor("Ana", UserRole.Analyst), "Corregida", DateTimeOffset.UtcNow);
        copyB.Discard(new Actor("Luis", UserRole.Supervisor), "No era un error", DateTimeOffset.UtcNow);
        await dbA.SaveChangesAsync();

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => dbB.SaveChangesAsync());
        var history = (await Client.GetFromJsonAsync<JsonElement>($"{Url}/{id}")).GetProperty("history");
        Assert.Equal(["Abierta", "En revisión", "Resuelta"], history.EnumerateArray().Select(e => Text(e, "description")));
    }

    [Fact]
    public async Task ManyPeopleStartingTheSameReviewLeaveOneWinner()
    {
        var id = await OpenIncidentAsync("R2");

        var responses = await Task.WhenAll(Enumerable.Range(1, 20).Select(n => SendAsync(id, "review", new { comment = $"Soy {n}" }, $"Analista {n}", "Analyst")));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(19, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    private async Task<(Guid Sales, Guid Billing)> ReconcileNovemberAsync()
    {
        var sales = await ImportAsync("VENTAS", "Sales", "ventas_noviembre.csv");
        var billing = await ImportAsync("FACTURAS", "Billing", "facturacion_noviembre.csv");
        using var response = await Client.PostAsJsonAsync("/api/reconciliations", new { salesBatchId = sales, billingBatchId = billing });
        response.EnsureSuccessStatusCode();
        return (sales, billing);
    }

    private async Task<Guid> OpenIncidentAsync(string rule)
    {
        await ImportAsync("VENTAS", "Sales", "ventas_noviembre.csv");
        return (await ListAsync()).Single(i => Text(i, "ruleCode") == rule).GetProperty("id").GetGuid();
    }

    private async Task<List<JsonElement>> ListAsync() =>
        [.. (await Client.GetFromJsonAsync<JsonElement>($"{Url}?status=Open")).GetProperty("items").EnumerateArray()];

    private async Task<JsonElement> ActAsync(Guid id, string action, object body, string name, string role, HttpStatusCode expected)
    {
        using var response = await SendAsync(id, action, body, name, role);
        Assert.Equal(expected, response.StatusCode);
        return await ReadJsonAsync(response);
    }

    private async Task<HttpResponseMessage> SendAsync(Guid id, string action, object body, string name, string role)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Url}/{id}/{action}") { Content = JsonContent.Create(body) };
        request.Headers.Add("X-Actor-Name", name);
        request.Headers.Add("X-Actor-Role", role);
        return await Client.SendAsync(request);
    }

    private static string? Text(JsonElement json, string name) => json.GetProperty(name).GetString();
}

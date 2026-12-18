namespace OpsControl.IntegrationTests;

public sealed class HealthTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task HealthIsHealthyAgainstTheRealDatabase()
    {
        // El health check de EF Core hace una consulta real: si pasa, la API habla con PostgreSQL
        var body = await Client.GetStringAsync(new Uri("/health", UriKind.Relative));

        Assert.Equal("Healthy", body);
    }
}

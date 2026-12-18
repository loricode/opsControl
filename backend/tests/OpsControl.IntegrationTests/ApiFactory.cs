using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Testcontainers.PostgreSql;

namespace OpsControl.IntegrationTests;

/// <summary>
/// Levanta la API completa en memoria contra un PostgreSQL 17 real y desechable en Docker.
/// Misma base de datos que producción: jsonb, índices únicos y claves foráneas se comportan de verdad.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Misma imagen que docker-compose: si pasa aquí, pasa allá
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public async Task InitializeAsync()
    {
        await _database.StartAsync();
        _ = Server; // arranca la API ya: aplica las migraciones una sola vez para todas las pruebas
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:OpsControl", _database.GetConnectionString());
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Auth:AllowActorHeaders", "true");
        // Cada ejecución, su propia carpeta de espera: nada se mezcla con la API que corre en local
        builder.UseSetting("Imports:StoragePath", Path.Combine(Path.GetTempPath(), "opscontrol-tests", Guid.NewGuid().ToString()));
    }

    /// <summary>Deja todas las tablas vacías (menos el historial de migraciones): cada prueba empieza de cero.</summary>
    public async Task ResetDatabaseAsync()
    {
        const string truncateAll = """
            DO $$
            DECLARE tables text;
            BEGIN
                SELECT string_agg(format('%I', tablename), ', ') INTO tables
                FROM pg_tables WHERE schemaname = 'public' AND tablename <> '__EFMigrationsHistory';
                EXECUTE 'TRUNCATE TABLE ' || tables || ' CASCADE';
            END $$;
            """;

        await using var connection = new NpgsqlConnection(_database.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(truncateAll, connection);
        await command.ExecuteNonQueryAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }
}

/// <summary>Todas las clases de pruebas de la API comparten un solo contenedor: arrancarlo cuesta segundos.</summary>
[CollectionDefinition(Name)]
public sealed class ApiTestGroup : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}

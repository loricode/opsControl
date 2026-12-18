using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpsControl.Application.Common;
using OpsControl.Application.Importing;
using OpsControl.Application.Incidents;
using OpsControl.Application.Reconciliation;
using OpsControl.Application.Sources;
using OpsControl.Infrastructure.Importing;
using OpsControl.Infrastructure.Persistence;
using OpsControl.Infrastructure.Persistence.Repositories;

namespace OpsControl.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registra base de datos y servicios técnicos (archivos, correo, colas...).</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("OpsControl")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'OpsControl'.");

        services.AddSingleton(TimeProvider.System);
        services.AddDbContext<OpsControlDbContext>(options =>
            options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());

        // El DbContext es la unidad de trabajo: el caso de uso confirma con IUnitOfWork sin saber que hay EF debajo
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<OpsControlDbContext>());
        services.AddScoped<IDataSourceRepository, DataSourceRepository>();
        services.AddScoped<IImportBatchRepository, ImportBatchRepository>();
        services.AddScoped<IReconciliationRepository, ReconciliationRepository>();
        services.AddScoped<IIncidentRepository, IncidentRepository>();

        // Importación (HU-01): lectores por formato, carpeta de espera, la cola y quien la atiende
        services.AddSingleton<IFileReader, CsvFileReader>();
        services.AddSingleton<IFileReader, ExcelFileReader>();
        services.AddSingleton<IFileStore>(new LocalFileStore(
            configuration["Imports:StoragePath"] ?? Path.Combine(Path.GetTempPath(), "opscontrol", "imports")));
        // Una sola instancia con dos caras: la subida la ve como IImportScheduler, el worker como canal
        services.AddSingleton<ImportChannel>();
        services.AddSingleton<IImportScheduler>(sp => sp.GetRequiredService<ImportChannel>());
        services.AddHostedService<ImportWorker>();

        services.AddHealthChecks().AddDbContextCheck<OpsControlDbContext>("database");

        return services;
    }

    /// <summary>
    /// Aplica las migraciones pendientes. Solo se usa si Database:MigrateOnStartup es true (Docker en local):
    /// en un entorno real el esquema se cambia con el script revisado de database/migrations, no al arrancar.
    /// </summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OpsControlDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}

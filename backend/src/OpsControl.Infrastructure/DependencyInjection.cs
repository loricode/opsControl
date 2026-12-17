using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpsControl.Infrastructure.Persistence;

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

        services.AddHealthChecks().AddDbContextCheck<OpsControlDbContext>("database");

        return services;
    }
}

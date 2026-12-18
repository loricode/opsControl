using Microsoft.Extensions.DependencyInjection;
using OpsControl.Application.Importing;
using OpsControl.Application.Incidents;
using OpsControl.Application.Reconciliation;
using OpsControl.Application.Sources;
using OpsControl.Application.Validation;

namespace OpsControl.Application;

public static class DependencyInjection
{
    /// <summary>Registra los casos de uso y servicios de la capa de aplicación.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Scoped: un servicio por petición HTTP, igual que el DbContext que usa por debajo
        services.AddScoped<DataSourceService>();
        services.AddScoped<ImportService>();
        services.AddScoped<ImportProcessor>();
        services.AddScoped<ReconciliationService>();
        services.AddScoped<IncidentService>();

        // Las reglas no guardan estado entre lotes: una instancia para toda la aplicación.
        // El orden de registro es el orden en que se configuran en una fuente nueva
        services.AddSingleton<IValidationRule, RequiredFieldsRule>();
        services.AddSingleton<IValidationRule, DateFormatRule>();
        services.AddSingleton<IValidationRule, AmountRangeRule>();
        services.AddSingleton<IValidationRule, DuplicateKeyRule>();
        services.AddSingleton<IValidationRule, FutureDateRule>();
        services.AddSingleton<ValidationEngine>();
        return services;
    }
}

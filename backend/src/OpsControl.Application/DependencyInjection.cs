using Microsoft.Extensions.DependencyInjection;

namespace OpsControl.Application;

public static class DependencyInjection
{
    /// <summary>Registra los casos de uso y servicios de la capa de aplicación.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        return services;
    }
}

using OpsControl.Domain.Common;

namespace OpsControl.Api.Auth;

/// <summary>
/// Quién hace la petición. Provisional hasta el inicio de sesión del módulo 08: entonces saldrá del token
/// y los endpoints no cambiarán, porque solo conocen esta clase.
/// </summary>
internal sealed class CurrentActor(IHttpContextAccessor http, IConfiguration configuration)
{
    public Actor Get()
    {
        // Cualquiera puede escribir un encabezado: sirve para desarrollar y probar, nunca en producción.
        // Sin el permiso explícito todos son analistas, el rol que menos puede
        var headers = http.HttpContext?.Request.Headers;
        if (configuration.GetValue<bool>("Auth:AllowActorHeaders")
            && headers?["X-Actor-Name"].ToString() is { Length: > 0 and <= 120 } name
            && Enum.TryParse<UserRole>(headers["X-Actor-Role"], out var role) && Enum.IsDefined(role))
            return new Actor(name, role);

        return new Actor("Analista (sin sesión)", UserRole.Analyst);
    }
}

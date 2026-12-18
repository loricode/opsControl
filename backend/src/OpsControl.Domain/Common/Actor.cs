namespace OpsControl.Domain.Common;

/// <summary>
/// Quién hace una acción. Es un objeto de valor: dos actores con el mismo nombre y rol son iguales.
/// El dominio no sabe de usuarios ni de autenticación; solo necesita el nombre y el rol para aplicar reglas.
/// </summary>
public sealed record Actor(string Name, UserRole Role)
{
    // Para las acciones que hace el propio sistema: validar, conciliar, abrir incidencias
    public static Actor SystemActor { get; } = new("Sistema", UserRole.Administrator);
}

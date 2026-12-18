using OpsControl.Application.Common;

namespace OpsControl.Application.Sources;

/// <summary>Los fallos esperados de las fuentes, en un solo lugar: mismo código, mismo mensaje, en toda la aplicación.</summary>
public static class DataSourceErrors
{
    public static AppError NotFound(Guid id) =>
        AppError.NotFound("sources.not_found", $"No existe la fuente de datos {id}.");

    public static AppError CodeTaken(string code) =>
        AppError.Conflict("sources.code_taken", $"Ya existe una fuente con el código {code}.");
}

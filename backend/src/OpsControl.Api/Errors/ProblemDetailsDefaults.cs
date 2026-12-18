namespace OpsControl.Api.Errors;

/// <summary>Lo que llevan TODOS los ProblemDetails de la API, salgan de un endpoint, del manejador o del propio servidor.</summary>
internal static class ProblemDetailsDefaults
{
    public static void Apply(ProblemDetailsContext context)
    {
        // El traceId permite buscar en los logs la petición exacta que falló
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;

        if (context.ProblemDetails is HttpValidationProblemDetails)
            context.ProblemDetails.Title = "Hay datos inválidos en la solicitud.";

        // Kestrel corta solo, antes de llegar al endpoint, cualquier cuerpo de más de ~30 MB: su título viene en inglés
        if (context.ProblemDetails.Status == StatusCodes.Status413PayloadTooLarge)
        {
            context.ProblemDetails.Title = "Solicitud demasiado grande";
            context.ProblemDetails.Detail = "El cuerpo de la petición supera el tamaño que acepta el servidor.";
        }

        // El 500 genérico de UseExceptionHandler: en español, y sin detalles internos (esos van al log con el mismo traceId)
        if (context.ProblemDetails.Status == StatusCodes.Status500InternalServerError)
        {
            context.ProblemDetails.Title = "Error interno del servidor";
            context.ProblemDetails.Detail = "Ocurrió un error inesperado. Comunica el traceId para encontrarlo en los logs.";
        }
    }
}

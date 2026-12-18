using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OpsControl.Application.Common;
using OpsControl.Domain.Common;

namespace OpsControl.Api.Errors;

/// <summary>
/// Las excepciones que NO son fallos del servidor, traducidas a su código real:
/// una regla del dominio rota o un duplicado es un 409; un cuerpo que no se puede leer (JSON roto, enum desconocido) es un 400.
/// Todo lo demás sigue al 500 genérico de UseExceptionHandler, sin filtrar detalles internos.
/// </summary>
internal sealed partial class ApiExceptionHandler(IProblemDetailsService problemDetails, ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ProblemDetails? problem = exception switch
        {
            // Antes que DomainException, de la que hereda: el primero que coincide gana
            ForbiddenActionException forbidden => new() { Status = StatusCodes.Status403Forbidden, Title = "Acción no permitida", Detail = forbidden.Message },
            DomainException domain => new() { Status = StatusCodes.Status409Conflict, Title = "Regla del negocio", Detail = domain.Message },
            ConcurrencyConflictException => new()
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conflicto",
                Detail = "Alguien cambió este registro al mismo tiempo. Vuelve a cargarlo antes de intentarlo de nuevo.",
            },
            // Red de seguridad: un duplicado que ningún caso de uso tradujo sigue siendo un 409, nunca un 500
            DuplicateKeyException => new() { Status = StatusCodes.Status409Conflict, Title = "Conflicto", Detail = "El recurso ya existe." },
            BadHttpRequestException bad => new()
            {
                Status = bad.StatusCode,
                Title = "Solicitud inválida",
                // Sirve igual para un JSON roto que para un formulario sin el archivo: no se adivina cuál fue
                Detail = "Falta un dato obligatorio o tiene un formato no admitido.",
            },
            _ => null,
        };

        if (problem is null)
            return false; // no es nuestra: que la maneje el siguiente (500 genérico)

        LogHandled(problem.Status!.Value, httpContext.Request.Path, exception.Message);

        httpContext.Response.StatusCode = problem.Status.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problem,
        });
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Petición rechazada con {StatusCode} en {Path}: {Reason}")]
    private partial void LogHandled(int statusCode, string path, string reason);
}

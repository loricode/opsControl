using Microsoft.AspNetCore.Http.HttpResults;
using OpsControl.Application.Common;

namespace OpsControl.Api.Errors;

/// <summary>Traduce un <see cref="AppError"/> de la aplicación a un ProblemDetails HTTP. El único lugar que sabe de códigos HTTP.</summary>
internal static class ResultExtensions
{
    public static ProblemHttpResult ToProblem(this AppError error)
    {
        var status = error.Type switch
        {
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };

        return TypedResults.Problem(
            statusCode: status,
            title: error.Type switch { ErrorType.NotFound => "Recurso no encontrado", ErrorType.Conflict => "Conflicto", _ => "Solicitud inválida" },
            detail: error.Message,
            // El código estable viaja aparte: el frontend decide qué mostrar sin leer el mensaje
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
    }
}

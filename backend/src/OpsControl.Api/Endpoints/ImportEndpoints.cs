using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using OpsControl.Api.Errors;
using OpsControl.Application.Importing;
using OpsControl.Domain.Common;

namespace OpsControl.Api.Endpoints;

/// <summary>HU-01: subir un archivo y seguir el estado de su lote.</summary>
internal static class ImportEndpoints
{
    // Hasta el módulo 08 no hay inicio de sesión: los lotes quedan a nombre de un analista genérico
    private static readonly Actor Uploader = new("Analista (sin sesión)", UserRole.Analyst);

    public static IEndpointRouteBuilder MapImportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/imports").WithTags("Imports");

        group.MapPost("/", UploadAsync).WithName("UploadImport")
            // La protección antifalsificación es para formularios con cookies; esta API no usa cookies
            .DisableAntiforgery()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapGet("/{id:guid}", GetAsync).WithName("GetImport")
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapGet("/{id:guid}/issues", GetIssuesAsync).WithName("GetImportIssues")
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapGet("/", ListAsync).WithName("ListImports");

        return app;
    }

    // 202 Accepted y no 201: el lote existe, pero el trabajo apenas empieza. Location dice dónde preguntar
    private static async Task<Results<Accepted<ImportBatchDto>, ProblemHttpResult>> UploadAsync(
        [FromForm] Guid dataSourceId, IFormFile file, ImportService service, CancellationToken ct)
    {
        await using var content = file.OpenReadStream();
        var command = new UploadFileCommand(dataSourceId, file.FileName, file.Length, content);
        var result = await service.UploadAsync(command, Uploader, ct);
        return result.IsSuccess
            ? TypedResults.Accepted($"/api/imports/{result.Value.Id}", result.Value)
            : result.Error!.ToProblem();
    }

    private static async Task<Results<Ok<ImportBatchDto>, ProblemHttpResult>> GetAsync(Guid id, ImportService service, CancellationToken ct)
    {
        var result = await service.GetAsync(id, ct);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem();
    }

    private static async Task<Results<Ok<ImportIssuesDto>, ProblemHttpResult>> GetIssuesAsync(Guid id, ImportService service, CancellationToken ct)
    {
        var result = await service.GetIssuesAsync(id, ct);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem();
    }

    private static async Task<Ok<IReadOnlyList<ImportBatchDto>>> ListAsync(Guid? dataSourceId, ImportService service, CancellationToken ct) =>
        TypedResults.Ok(await service.ListAsync(dataSourceId, ct));
}

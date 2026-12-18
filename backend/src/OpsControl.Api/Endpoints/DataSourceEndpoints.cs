using Microsoft.AspNetCore.Http.HttpResults;
using OpsControl.Api.Errors;
using OpsControl.Application.Sources;

namespace OpsControl.Api.Endpoints;

/// <summary>HU-08: el administrador configura las fuentes de datos. Un módulo = un grupo de rutas.</summary>
internal static class DataSourceEndpoints
{
    public static IEndpointRouteBuilder MapDataSourceEndpoints(this IEndpointRouteBuilder app)
    {
        // Prefijo, etiqueta de OpenAPI y (en el módulo 08) la autorización se declaran una sola vez para todo el grupo
        var group = app.MapGroup("/api/data-sources").WithTags("DataSources");

        group.MapGet("/", ListAsync).WithName("ListDataSources");
        // Los éxitos se documentan solos con Results<…>; los ProblemDetails no dicen su código, así que se declaran
        group.MapGet("/{id:guid}", GetAsync).WithName("GetDataSource")
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost("/", CreateAsync).WithName("CreateDataSource")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPut("/{id:guid}", UpdateAsync).WithName("UpdateDataSource")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Ok<IReadOnlyList<DataSourceDto>>> ListAsync(DataSourceService service, CancellationToken ct) =>
        TypedResults.Ok(await service.ListAsync(ct));

    // Results<…> declara TODAS las respuestas posibles: el compilador impide devolver otra distinta
    private static async Task<Results<Ok<DataSourceDto>, ProblemHttpResult>> GetAsync(Guid id, DataSourceService service, CancellationToken ct)
    {
        var result = await service.GetAsync(id, ct);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem();
    }

    private static async Task<Results<Created<DataSourceDto>, ProblemHttpResult>> CreateAsync(
        CreateDataSourceRequest request, DataSourceService service, CancellationToken ct)
    {
        var result = await service.CreateAsync(new CreateDataSourceCommand(request.Code, request.Name, request.Kind!.Value), ct);
        return result.IsSuccess
            ? TypedResults.Created($"/api/data-sources/{result.Value.Id}", result.Value)
            : result.Error!.ToProblem();
    }

    private static async Task<Results<Ok<DataSourceDto>, ProblemHttpResult>> UpdateAsync(
        Guid id, UpdateDataSourceRequest request, DataSourceService service, CancellationToken ct)
    {
        var result = await service.UpdateAsync(id, new UpdateDataSourceCommand(request.Name, request.IsActive), ct);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem();
    }
}

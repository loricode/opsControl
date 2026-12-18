using Microsoft.AspNetCore.Http.HttpResults;
using OpsControl.Api.Errors;
using OpsControl.Application.Reconciliation;

namespace OpsControl.Api.Endpoints;

/// <summary>Los dos lotes a comparar. El orden lo dan los nombres, no la posición.</summary>
internal sealed record ReconcileRequest(Guid SalesBatchId, Guid BillingBatchId);

/// <summary>HU-03: conciliar ventas con facturación y consultar el resultado.</summary>
internal static class ReconciliationEndpoints
{
    public static IEndpointRouteBuilder MapReconciliationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reconciliations").WithTags("Reconciliations");

        group.MapPost("/", RunAsync).WithName("RunReconciliation")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapGet("/{id:guid}", GetAsync).WithName("GetReconciliation")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    // 201 y no 202: aquí no hay archivo que leer, comparar es rápido y la respuesta ya trae el resultado
    private static async Task<Results<Created<ReconciliationDto>, ProblemHttpResult>> RunAsync(
        ReconcileRequest request, ReconciliationService service, CancellationToken ct)
    {
        var result = await service.RunAsync(request.SalesBatchId, request.BillingBatchId, ct);
        return result.IsSuccess
            ? TypedResults.Created($"/api/reconciliations/{result.Value.Id}", result.Value)
            : result.Error!.ToProblem();
    }

    private static async Task<Results<Ok<ReconciliationDto>, ProblemHttpResult>> GetAsync(Guid id, ReconciliationService service, CancellationToken ct)
    {
        var result = await service.GetAsync(id, ct);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem();
    }
}

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using OpsControl.Api.Auth;
using OpsControl.Api.Errors;
using OpsControl.Application.Common;
using OpsControl.Application.Incidents;
using OpsControl.Domain.Incidents;

namespace OpsControl.Api.Endpoints;

public sealed record AssignIncidentRequest(
    [property: Required(ErrorMessage = "Indica a qué analista se asigna.")]
    [property: StringLength(120, ErrorMessage = "El nombre admite hasta 120 caracteres.")]
    string Analyst);

public sealed record ReviewIncidentRequest(
    [property: StringLength(2000, ErrorMessage = "El comentario admite hasta 2000 caracteres.")]
    string? Comment);

public sealed record CloseIncidentRequest(
    [property: Required(ErrorMessage = "Para cerrar una incidencia hay que explicar por qué.")]
    [property: StringLength(2000, ErrorMessage = "El comentario admite hasta 2000 caracteres.")]
    string Comment);

/// <summary>
/// Los filtros de la bandeja, desde la query string: /api/incidents?status=Open&amp;search=cliente&amp;page=2.
/// La validación integrada de .NET 10 los revisa antes de llegar al endpoint, igual que un cuerpo JSON.
/// </summary>
// [FromQuery(Name)]: la query string va en camelCase como el JSON (?status=Open), no como la propiedad de C#
public sealed record IncidentSearchRequest(
    [FromQuery(Name = "status")] IncidentStatus? Status,
    [FromQuery(Name = "priority")] IncidentPriority? Priority,
    [FromQuery(Name = "rule")][property: StringLength(16, ErrorMessage = "La regla admite hasta 16 caracteres.")] string? Rule,
    [FromQuery(Name = "assignedTo")][property: StringLength(120, ErrorMessage = "El responsable admite hasta 120 caracteres.")] string? AssignedTo,
    [FromQuery(Name = "search")][property: StringLength(100, ErrorMessage = "La búsqueda admite hasta 100 caracteres.")] string? Search,
    [FromQuery(Name = "page")][property: Range(1, int.MaxValue, ErrorMessage = "La página empieza en 1.")] int? Page,
    [FromQuery(Name = "pageSize")][property: Range(1, IncidentSearch.MaxPageSize, ErrorMessage = "Se piden entre 1 y 100 incidencias por página.")] int? PageSize,
    [FromQuery(Name = "sort")] IncidentSort? Sort,
    [FromQuery(Name = "desc")] bool? Desc)
{
    public IncidentSearch ToSearch() => new(
        Status, Priority, Rule, AssignedTo, Search,
        Page ?? 1, PageSize ?? IncidentSearch.DefaultPageSize, Sort ?? IncidentSort.Priority, Desc ?? false);
}

/// <summary>HU-04 y HU-05: la bandeja de incidencias y sus acciones.</summary>
internal static class IncidentEndpoints
{
    public static IEndpointRouteBuilder MapIncidentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/incidents").WithTags("Incidents");
        group.MapGet("/", SearchAsync).WithName("SearchIncidents").ProducesValidationProblem();
        group.MapGet("/{id:guid}", GetAsync).WithName("GetIncident").ProducesProblem(StatusCodes.Status404NotFound);

        // Una ruta por acción y no un PUT del estado: el cliente dice qué quiere hacer, no cómo debe quedar la fila
        var actions = app.MapGroup("/api/incidents/{id:guid}").WithTags("Incidents")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        actions.MapPost("/assign", AssignAsync).WithName("AssignIncident");
        actions.MapPost("/review", ReviewAsync).WithName("ReviewIncident");
        actions.MapPost("/resolve", ResolveAsync).WithName("ResolveIncident");
        actions.MapPost("/discard", DiscardAsync).WithName("DiscardIncident");

        return app;
    }

    // [AsParameters]: cada propiedad del record es un parámetro de la query string
    private static async Task<Ok<PageDto<IncidentDto>>> SearchAsync(
        [AsParameters] IncidentSearchRequest request, IncidentService service, CancellationToken ct) =>
        TypedResults.Ok(await service.SearchAsync(request.ToSearch(), ct));

    private static async Task<Results<Ok<IncidentDetailDto>, ProblemHttpResult>> GetAsync(Guid id, IncidentService service, CancellationToken ct) =>
        Respond(await service.GetAsync(id, ct));

    private static async Task<Results<Ok<IncidentDetailDto>, ProblemHttpResult>> AssignAsync(
        Guid id, AssignIncidentRequest request, IncidentService service, CurrentActor actor, CancellationToken ct) =>
        Respond(await service.AssignAsync(id, request.Analyst, actor.Get(), ct));

    private static async Task<Results<Ok<IncidentDetailDto>, ProblemHttpResult>> ReviewAsync(
        Guid id, ReviewIncidentRequest request, IncidentService service, CurrentActor actor, CancellationToken ct) =>
        Respond(await service.StartReviewAsync(id, request.Comment, actor.Get(), ct));

    private static async Task<Results<Ok<IncidentDetailDto>, ProblemHttpResult>> ResolveAsync(
        Guid id, CloseIncidentRequest request, IncidentService service, CurrentActor actor, CancellationToken ct) =>
        Respond(await service.ResolveAsync(id, request.Comment, actor.Get(), ct));

    private static async Task<Results<Ok<IncidentDetailDto>, ProblemHttpResult>> DiscardAsync(
        Guid id, CloseIncidentRequest request, IncidentService service, CurrentActor actor, CancellationToken ct) =>
        Respond(await service.DiscardAsync(id, request.Comment, actor.Get(), ct));

    private static Results<Ok<IncidentDetailDto>, ProblemHttpResult> Respond(Result<IncidentDetailDto> result) =>
        result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem();
}

using OpsControl.Domain.Incidents;

namespace OpsControl.Application.Incidents;

/// <summary>Por qué se ordena la bandeja. Siempre con desempates fijos: sin ellos, una página podría repetir filas de otra.</summary>
public enum IncidentSort
{
    Priority,
    CreatedAt,
    Reference,
}

/// <summary>
/// Qué incidencias pide la bandeja. Todos los filtros son opcionales y se combinan con Y.
/// </summary>
/// <param name="Text">Busca dentro del título, sin distinguir mayúsculas: "cliente" encuentra "La columna cliente es obligatoria."</param>
/// <param name="Page">Empieza en 1.</param>
public sealed record IncidentSearch(
    IncidentStatus? Status = null,
    IncidentPriority? Priority = null,
    string? RuleCode = null,
    string? AssignedTo = null,
    string? Text = null,
    int Page = 1,
    int PageSize = IncidentSearch.DefaultPageSize,
    IncidentSort Sort = IncidentSort.Priority,
    bool Descending = false)
{
    public const int DefaultPageSize = 25;

    // Lo que una pantalla puede mostrar de una vez. Más filas por página solo hacen más lenta la respuesta
    public const int MaxPageSize = 100;

    public int Skip => (Page - 1) * PageSize;
}

/// <summary>Una página y el total que cumple los filtros: con el total, la tabla sabe cuántas páginas hay.</summary>
public sealed record PageDto<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

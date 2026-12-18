using System.ComponentModel.DataAnnotations;
using OpsControl.Domain.Sources;

namespace OpsControl.Api.Endpoints;

// Lo que llega por HTTP. La validación integrada de .NET 10 revisa estos atributos antes de entrar al endpoint:
// si algo falla, responde 400 con la lista de errores por campo y el handler ni se ejecuta.

public sealed record CreateDataSourceRequest(
    [property: Required(ErrorMessage = "El código es obligatorio.")]
    [property: StringLength(32, ErrorMessage = "El código admite hasta 32 caracteres.")]
    [property: RegularExpression("^[A-Za-z0-9_-]+$", ErrorMessage = "El código solo admite letras, números, guion y guion bajo.")]
    string Code,
    [property: Required(ErrorMessage = "El nombre es obligatorio.")]
    [property: StringLength(120, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 120 caracteres.")]
    string Name,
    // Nullable a propósito: si el cliente lo omite, no queremos que valga Sales (el 0 del enum) en silencio
    [property: Required(ErrorMessage = "El tipo es obligatorio: Sales o Billing.")]
    SourceKind? Kind);

public sealed record UpdateDataSourceRequest(
    [property: Required(ErrorMessage = "El nombre es obligatorio.")]
    [property: StringLength(120, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 120 caracteres.")]
    string Name,
    bool IsActive);

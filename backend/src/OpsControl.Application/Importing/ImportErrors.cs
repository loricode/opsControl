using OpsControl.Application.Common;

namespace OpsControl.Application.Importing;

public static class ImportErrors
{
    public static AppError NotFound(Guid id) =>
        AppError.NotFound("imports.not_found", $"No existe el lote {id}.");

    public static AppError EmptyFile() =>
        AppError.Validation("imports.empty_file", "El archivo está vacío.");

    public static AppError FileTooLarge() =>
        AppError.Validation("imports.file_too_large", $"El archivo supera el límite de {ImportLimits.MaxFileBytes / 1024 / 1024} MB.");

    public static AppError UnsupportedFormat(string extension, IEnumerable<string> supported) =>
        AppError.Validation("imports.unsupported_format",
            $"El formato '{extension}' no se puede importar. Formatos aceptados: {string.Join(", ", supported)}.");

    public static AppError SourceInactive(string code) =>
        AppError.Conflict("sources.inactive", $"La fuente {code} está desactivada y no recibe archivos.");
}

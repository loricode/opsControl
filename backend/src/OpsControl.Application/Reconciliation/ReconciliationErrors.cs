using OpsControl.Application.Common;
using OpsControl.Domain.Sources;

namespace OpsControl.Application.Reconciliation;

public static class ReconciliationErrors
{
    public static AppError NotFound(Guid id) =>
        AppError.NotFound("reconciliations.not_found", $"No existe la conciliación {id}.");

    public static AppError BatchNotProcessed(string fileName) =>
        AppError.Conflict("reconciliations.batch_not_processed", $"El lote {fileName} no está procesado y no se puede conciliar.");

    public static AppError WrongSource(string fileName, SourceKind expected) =>
        AppError.Validation("reconciliations.wrong_source",
            $"El lote {fileName} no es de {(expected == SourceKind.Sales ? "ventas" : "facturación")}.");
}

namespace OpsControl.Application.Importing;

/// <summary>
/// "Hay un lote nuevo": es todo lo que la subida necesita decir. Quién lo procesa, y cuándo, no es asunto suyo.
/// (No se llama IImportQueue: CA1711 reserva el sufijo Queue para las colecciones de verdad).
/// </summary>
public interface IImportScheduler
{
    ValueTask ScheduleAsync(Guid batchId, CancellationToken cancellationToken);
}

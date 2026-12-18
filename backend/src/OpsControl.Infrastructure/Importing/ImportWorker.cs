using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpsControl.Application.Importing;

namespace OpsControl.Infrastructure.Importing;

/// <summary>
/// Vive lo mismo que la API: espera lotes en el canal y los procesa de uno en uno.
/// Es un singleton, así que pide un scope (y con él un DbContext nuevo) por cada lote.
/// </summary>
internal sealed partial class ImportWorker(ImportChannel channel, IServiceScopeFactory scopes, ILogger<ImportWorker> logger)
    : BackgroundService
{
    private const string UnexpectedError = "Error inesperado al procesar el archivo. Busca el id del lote en los logs.";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RequeuePendingAsync(stoppingToken);

        await foreach (var batchId in channel.ReadAllAsync(stoppingToken))
            await ProcessSafelyAsync(batchId, stoppingToken);
    }

    /// <summary>La cola está en memoria: si la API se reinició, los lotes Pendientes de la base vuelven a la fila.</summary>
    private async Task RequeuePendingAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var pending = await scope.ServiceProvider.GetRequiredService<IImportBatchRepository>().ListPendingIdsAsync(stoppingToken);
            foreach (var batchId in pending)
                await channel.ScheduleAsync(batchId, stoppingToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Una excepción que escapa de ExecuteAsync detiene la API entera: aquí solo se registra
            LogRequeueFailed(ex);
        }
    }

    private async Task ProcessSafelyAsync(Guid batchId, CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ImportProcessor>().ProcessAsync(batchId, stoppingToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Un archivo que rompe algo no puede detener la cola ni quedar Pendiente para siempre
            LogProcessingFailed(ex, batchId);
            await RejectSafelyAsync(batchId, stoppingToken);
        }
    }

    private async Task RejectSafelyAsync(Guid batchId, CancellationToken stoppingToken)
    {
        try
        {
            // Scope nuevo: el DbContext anterior quedó con cambios a medias que no se deben guardar
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ImportProcessor>().RejectAsync(batchId, UnexpectedError, stoppingToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogProcessingFailed(ex, batchId);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "No se pudo procesar el lote {BatchId}")]
    private partial void LogProcessingFailed(Exception exception, Guid batchId);

    [LoggerMessage(Level = LogLevel.Error, Message = "No se pudieron reencolar los lotes pendientes")]
    private partial void LogRequeueFailed(Exception exception);
}

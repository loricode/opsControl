using System.Threading.Channels;
using OpsControl.Application.Importing;

namespace OpsControl.Infrastructure.Importing;

/// <summary>
/// La cola entre la petición HTTP (escribe) y el servicio en segundo plano (lee), en memoria.
/// Channel&lt;T&gt; es seguro entre hilos y deja esperar sin bloquear: no hace falta lock ni sondeo.
/// </summary>
internal sealed class ImportChannel : IImportScheduler
{
    // Acotada: si llegan más lotes de los que se alcanzan a procesar, la subida espera en vez de llenar la memoria
    private readonly Channel<Guid> _channel = Channel.CreateBounded<Guid>(new BoundedChannelOptions(1_000)
    {
        SingleReader = true,
        FullMode = BoundedChannelFullMode.Wait,
    });

    public ValueTask ScheduleAsync(Guid id, CancellationToken ct) => _channel.Writer.WriteAsync(id, ct);

    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
}

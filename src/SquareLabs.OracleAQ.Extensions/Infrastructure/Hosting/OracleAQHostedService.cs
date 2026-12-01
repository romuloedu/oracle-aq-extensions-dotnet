using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Hosting;

/// <summary>
/// Serviço em segundo plano que inicia um consumidor para cada listener descoberto.
/// </summary>
/// <param name="registry">Catálogo de listeners.</param>
/// <param name="consumer">Consumidor de filas.</param>
/// <param name="udtValidator">Validador das classes UDT geradas.</param>
/// <param name="logger">Logger do componente.</param>
internal sealed partial class OracleAQHostedService(
    IListenerRegistry registry,
    IQueueConsumer consumer,
    IUdtClassValidator udtValidator,
    ILogger<OracleAQHostedService> logger) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var listeners = registry.Listeners;
        if (listeners.Count == 0)
        {
            LogNoListeners();
            return;
        }

        udtValidator.Validate(listeners);
        LogStarting(listeners.Count);

        var tasks = listeners.Select(l => Task.Run(() => consumer.RunAsync(l, stoppingToken), stoppingToken));
        await Task.WhenAll(tasks).ConfigureAwait(false);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Nenhum listener IOracleAQListener<T> foi encontrado.")]
    private partial void LogNoListeners();

    [LoggerMessage(Level = LogLevel.Information, Message = "Orquestrador Oracle AQ iniciando {Count} listener(s).")]
    private partial void LogStarting(int count);
}

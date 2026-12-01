using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Application.Options;
using SquareLabs.OracleAQ.Extensions.Domain.Enums;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Hosting;

/// <summary>
/// Serviço em segundo plano que inicia um consumidor para cada listener descoberto.
/// </summary>
/// <param name="registry">Catálogo de listeners.</param>
/// <param name="consumer">Consumidor de filas.</param>
/// <param name="udtRegistrar">Validador de classes UDT.</param>
/// <param name="options">Opções dos listeners.</param>
/// <param name="logger">Logger do componente.</param>
internal sealed partial class OracleAQHostedService(
    IListenerRegistry registry,
    IQueueConsumer consumer,
    IUdtTypeRegistrar udtRegistrar,
    OracleAQListenerOptions options,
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

        LogStarting(listeners.Count, options.CompatibilityLevel);

        // No dequeue via PL/SQL o driver nunca resolve o UDT, então não há classes IOracleCustomType a validar.
        if (!options.CompatibilityLevel.RequiresPlSqlDequeue())
        {
            udtRegistrar.Register(AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => listeners.Any(l => l.ListenerType.Assembly == a || l.MessageType.Assembly == a)));
        }

        var tasks = listeners.Select(l => Task.Run(() => consumer.RunAsync(l, stoppingToken), stoppingToken));
        await Task.WhenAll(tasks).ConfigureAwait(false);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Nenhum listener IOracleAQListener<T> foi encontrado.")]
    private partial void LogNoListeners();

    [LoggerMessage(Level = LogLevel.Information, Message = "Orquestrador Oracle AQ iniciando {Count} listener(s) com compatibilidade {Level}.")]
    private partial void LogStarting(int count, Domain.Enums.OracleCompatibilityLevel level);
}

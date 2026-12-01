using System.Data;
using Microsoft.Extensions.Logging;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Application.Options;
using SquareLabs.OracleAQ.Extensions.Domain.Models;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging;

/// <summary>
/// Consome a fila de um listener em laço contínuo, com uma transação por mensagem e reconexão automática.
/// </summary>
/// <remarks>
/// Fluxo de cada mensagem: inicia a transação → dequeue → listener → <c>COMMIT</c>.
/// Se o listener lançar exceção, a transação sofre <c>ROLLBACK</c> e a mensagem volta para a fila
/// (sujeita ao <c>max_retries</c> da fila Oracle).
/// </remarks>
/// <param name="connectionFactory">Fábrica de conexões Oracle.</param>
/// <param name="strategyFactory">Seletor da estratégia de dequeue.</param>
/// <param name="dispatcher">Entrega a mensagem ao listener.</param>
/// <param name="options">Opções dos listeners.</param>
/// <param name="logger">Logger do componente.</param>
internal sealed partial class QueueConsumer(
    IOracleConnectionFactory connectionFactory,
    IDequeueStrategyFactory strategyFactory,
    IMessageDispatcher dispatcher,
    OracleAQListenerOptions options,
    ILogger<QueueConsumer> logger) : IQueueConsumer
{
    /// <inheritdoc />
    public async Task RunAsync(ListenerDescriptor listener, CancellationToken stoppingToken)
    {
        ArgumentNullException.ThrowIfNull(listener);

        var strategy = strategyFactory.Create(listener);
        LogStarting(listener.DisplayName, strategy.GetType().Name);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(listener, strategy, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                LogFailure(ex, listener.Queue.Value, options.RetryDelay.TotalSeconds);

                try
                {
                    await Task.Delay(options.RetryDelay, stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        LogStopped(listener.DisplayName);
    }

    private async Task ConsumeAsync(ListenerDescriptor listener, IDequeueStrategy strategy, CancellationToken stoppingToken)
    {
        await using var connection = await connectionFactory.OpenAsync(stoppingToken).ConfigureAwait(false);
        LogConnected(listener.Queue.Value);

        while (!stoppingToken.IsCancellationRequested && connection.State == ConnectionState.Open)
        {
            await using var transaction = await connection.BeginTransactionAsync(stoppingToken).ConfigureAwait(false);

            var message = await strategy.DequeueAsync(connection, listener, stoppingToken).ConfigureAwait(false);
            if (message is null)
            {
                await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
                continue;
            }

            await dispatcher.DispatchAsync(listener, message, stoppingToken).ConfigureAwait(false);

            // O listener já concluiu: confirma mesmo que o encerramento tenha sido solicitado, evitando reprocessamento.
            await transaction.CommitAsync(CancellationToken.None).ConfigureAwait(false);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Iniciando consumo do listener {ListenerName} com a estratégia {Strategy}.")]
    private partial void LogStarting(string listenerName, string strategy);

    [LoggerMessage(Level = LogLevel.Information, Message = "Conexão estabelecida para a fila '{QueueName}'. Aguardando mensagens...")]
    private partial void LogConnected(string queueName);

    [LoggerMessage(Level = LogLevel.Error, Message = "Falha ao consumir a fila '{QueueName}'. Nova tentativa em {DelaySeconds}s.")]
    private partial void LogFailure(Exception exception, string queueName, double delaySeconds);

    [LoggerMessage(Level = LogLevel.Information, Message = "Consumo do listener {ListenerName} encerrado.")]
    private partial void LogStopped(string listenerName);
}

using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Application.Options;
using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;
using SquareLabs.OracleAQ.Extensions.Domain.Models;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Strategies;

/// <summary>
/// Consome filas com payload UDT usando <see cref="OracleAQQueue"/> do driver ODP.NET.
/// Indicada para Oracle 11g, 12c, 18c e 19c.
/// </summary>
/// <param name="options">Opções dos listeners.</param>
/// <param name="mapper">Mapeador do payload UDT para a mensagem.</param>
/// <param name="logger">Logger do componente.</param>
internal sealed partial class NativeUdtDequeueStrategy(
    OracleAQListenerOptions options,
    IUdtMapper mapper,
    ILogger<NativeUdtDequeueStrategy> logger) : IDequeueStrategy
{
    /// <summary>ORA-25228: tempo limite do dequeue esgotado sem mensagens disponíveis.</summary>
    internal const int DequeueTimeoutErrorNumber = 25228;

    /// <inheritdoc />
    public Task<object?> DequeueAsync(OracleConnection connection, ListenerDescriptor listener, CancellationToken cancellationToken)
    {
        if (!options.TryGetUdtTypeName(listener.Queue, out var udtTypeName))
        {
            throw new OracleAQConfigurationException(
                $"A fila '{listener.Queue}' não possui UDT registrado. Use options.RegisterQueueUdt(\"{listener.Queue}\", \"TIPO_UDT\").");
        }

        // O driver expõe apenas dequeue síncrono; a espera é limitada por DequeueWaitSeconds,
        // permitindo que o cancelamento seja observado a cada ciclo.
        return Task.Run(() => Dequeue(connection, listener, udtTypeName), cancellationToken);
    }

    private object? Dequeue(OracleConnection connection, ListenerDescriptor listener, string udtTypeName)
    {
        using var queue = new OracleAQQueue(listener.Queue.Value, connection, OracleAQMessageType.Udt, udtTypeName);

        var dequeueOptions = new OracleAQDequeueOptions
        {
            Wait = options.DequeueWaitSeconds,
            Visibility = OracleAQVisibilityMode.OnCommit,
            DequeueMode = OracleAQDequeueMode.Remove,
            NavigationMode = OracleAQNavigationMode.FirstMessage,
        };

        try
        {
            var message = queue.Dequeue(dequeueOptions);
            if (message?.Payload is null)
            {
                return null;
            }

            LogMessageReceived(listener.Queue.Value);
            return mapper.Map(message.Payload, listener.MessageType);
        }
        catch (OracleException ex) when (ex.Number == DequeueTimeoutErrorNumber)
        {
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Mensagem UDT recebida da fila '{QueueName}'.")]
    private partial void LogMessageReceived(string queueName);
}

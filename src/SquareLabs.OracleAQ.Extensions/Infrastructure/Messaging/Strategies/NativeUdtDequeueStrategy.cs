using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Application.Options;
using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;
using SquareLabs.OracleAQ.Extensions.Domain.Models;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Strategies;

/// <summary>
/// Consome filas com payload UDT usando <see cref="OracleAQQueue"/> do driver ODP.NET.
/// O objeto recebido é a classe gerada pelo source generator, que se converte na mensagem do listener.
/// </summary>
/// <param name="options">Opções dos listeners.</param>
/// <param name="logger">Logger do componente.</param>
internal sealed partial class NativeUdtDequeueStrategy(
    OracleAQListenerOptions options,
    ILogger<NativeUdtDequeueStrategy> logger) : IDequeueStrategy
{
    /// <summary>ORA-25228: tempo limite do dequeue esgotado sem mensagens disponíveis.</summary>
    internal const int DequeueTimeoutErrorNumber = 25228;

    /// <inheritdoc />
    public Task<object?> DequeueAsync(OracleConnection connection, ListenerDescriptor listener, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(listener);

        // O driver expõe apenas dequeue síncrono; a espera é limitada por DequeueWaitSeconds,
        // permitindo que o cancelamento seja observado a cada ciclo.
        return Task.Run(() => Dequeue(connection, listener), cancellationToken);
    }

    private object? Dequeue(OracleConnection connection, ListenerDescriptor listener)
    {
        using var queue = new OracleAQQueue(listener.Queue.Value, connection, OracleAQMessageType.Udt, listener.UdtType.Value);

        var dequeueOptions = new OracleAQDequeueOptions
        {
            Wait = options.DequeueWaitSeconds,
            Visibility = OracleAQVisibilityMode.OnCommit,
            DequeueMode = OracleAQDequeueMode.Remove,
            NavigationMode = OracleAQNavigationMode.FirstMessage,
        };

        OracleAQMessage? message;
        try
        {
            message = queue.Dequeue(dequeueOptions);
        }
        catch (OracleException ex) when (ex.Number == DequeueTimeoutErrorNumber)
        {
            return null;
        }

        if (message?.Payload is null)
        {
            return null;
        }

        LogMessageReceived(listener.Queue.Value);
        return Convert(message.Payload, listener);
    }

    private static object Convert(object payload, ListenerDescriptor listener)
    {
        if (payload is not IOracleUdtPayload udt)
        {
            throw new MessageMappingException(
                $"O payload '{payload.GetType().FullName}' da fila '{listener.Queue}' não é uma classe UDT gerada ([OracleUdt]).");
        }

        try
        {
            return udt.ToMessage();
        }
        catch (Exception ex) when (ex is InvalidCastException or OverflowException or FormatException)
        {
            throw new MessageMappingException(
                $"Não foi possível converter o payload da fila '{listener.Queue}' para '{listener.MessageType.Name}'.", ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Mensagem recebida da fila '{QueueName}'.")]
    private partial void LogMessageReceived(string queueName);
}

using System.Data;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Application.Options;
using SquareLabs.OracleAQ.Extensions.Domain.Models;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Strategies;

/// <summary>
/// Consome filas com payload <c>RAW</c> que carrega JSON (UTF-8) usando <c>DBMS_AQ.DEQUEUE</c> via PL/SQL.
/// Indicada para Oracle 10g, onde o driver não resolve UDTs, mas também utilizável em qualquer versão
/// quando a fila é registrada com <see cref="OracleAQListenerOptions.RegisterRawJsonQueue"/>.
/// </summary>
/// <param name="options">Opções dos listeners.</param>
/// <param name="mapper">Mapeador de JSON para a mensagem.</param>
/// <param name="logger">Logger do componente.</param>
internal sealed partial class RawJsonDequeueStrategy(
    OracleAQListenerOptions options,
    IJsonMessageMapper mapper,
    ILogger<RawJsonDequeueStrategy> logger) : IDequeueStrategy
{
    private const int PayloadBufferSize = 32767;

    /// <summary>
    /// Bloco PL/SQL de dequeue. Compatível com 10g: usa apenas <c>DBMS_AQ</c> e <c>UTL_RAW</c>.
    /// O timeout (ORA-25228) é convertido em "nenhuma mensagem" e os demais erros são repropagados.
    /// </summary>
    internal const string DequeueScript = """
        DECLARE
            l_dequeue_options    DBMS_AQ.DEQUEUE_OPTIONS_T;
            l_message_properties DBMS_AQ.MESSAGE_PROPERTIES_T;
            l_message_id         RAW(16);
            l_payload            RAW(32767);
        BEGIN
            l_dequeue_options.wait       := :wait_seconds;
            l_dequeue_options.visibility := DBMS_AQ.ON_COMMIT;
            l_dequeue_options.navigation := DBMS_AQ.FIRST_MESSAGE;

            DBMS_AQ.DEQUEUE(
                queue_name         => :queue_name,
                dequeue_options    => l_dequeue_options,
                message_properties => l_message_properties,
                payload            => l_payload,
                msgid              => l_message_id);

            :payload_output := UTL_RAW.CAST_TO_VARCHAR2(l_payload);
            :dequeued       := 1;
        EXCEPTION
            WHEN OTHERS THEN
                IF SQLCODE = -25228 THEN
                    :payload_output := NULL;
                    :dequeued       := 0;
                ELSE
                    RAISE;
                END IF;
        END;
        """;

    /// <inheritdoc />
    public async Task<object?> DequeueAsync(OracleConnection connection, ListenerDescriptor listener, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.BindByName = true;
        command.CommandText = DequeueScript;

        command.Parameters.Add("wait_seconds", OracleDbType.Int32, options.DequeueWaitSeconds, ParameterDirection.Input);
        command.Parameters.Add("queue_name", OracleDbType.Varchar2, listener.Queue.Value, ParameterDirection.Input);
        var payload = command.Parameters.Add("payload_output", OracleDbType.Varchar2, PayloadBufferSize, null, ParameterDirection.Output);
        var dequeued = command.Parameters.Add("dequeued", OracleDbType.Int32, ParameterDirection.Output);

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        if (Convert.ToInt32(dequeued.Value.ToString(), System.Globalization.CultureInfo.InvariantCulture) == 0)
        {
            return null;
        }

        var json = payload.Value?.ToString();
        if (string.IsNullOrWhiteSpace(json) || json == "null")
        {
            return null;
        }

        LogMessageReceived(listener.Queue.Value);
        return mapper.Map(json, listener.MessageType);
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Mensagem RAW/JSON recebida da fila '{QueueName}'.")]
    private partial void LogMessageReceived(string queueName);
}

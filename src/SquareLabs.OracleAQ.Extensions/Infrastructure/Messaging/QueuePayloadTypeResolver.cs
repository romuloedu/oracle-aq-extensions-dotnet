using System.Collections.Concurrent;
using System.Data;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Application.Options;
using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;
using SquareLabs.OracleAQ.Extensions.Domain.Models;
using SquareLabs.OracleAQ.Extensions.Domain.ValueObjects;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging;

/// <summary>
/// Resolve o tipo do payload de uma fila: configuração explícita, atributo do listener ou catálogo do banco.
/// </summary>
/// <param name="options">Opções dos listeners.</param>
/// <param name="logger">Logger do componente.</param>
internal sealed partial class QueuePayloadTypeResolver(
    OracleAQListenerOptions options,
    ILogger<QueuePayloadTypeResolver> logger) : IQueuePayloadTypeResolver
{
    private const string CatalogQuery = """
        SELECT qt.type, qt.object_type
          FROM all_queues q
          JOIN all_queue_tables qt
            ON qt.owner = q.owner
           AND qt.queue_table = q.queue_table
         WHERE q.name = :queue_name
           AND q.owner = NVL(:owner, SYS_CONTEXT('USERENV', 'CURRENT_SCHEMA'))
        """;

    private readonly ConcurrentDictionary<OracleIdentifier, OracleIdentifier> _cache = new();

    /// <inheritdoc />
    public async Task<OracleIdentifier> ResolveAsync(OracleConnection connection, ListenerDescriptor listener, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(listener);

        if (_cache.TryGetValue(listener.Queue, out var cached))
        {
            return cached;
        }

        OracleIdentifier resolved;
        if (options.TryGetUdtTypeName(listener.Queue, out var configured))
        {
            resolved = OracleIdentifier.Parse(configured);
            LogResolved(listener.Queue.Value, resolved.Value, "options.RegisterQueueUdt");
        }
        else if (listener.UdtType is { } declared)
        {
            resolved = declared;
            LogResolved(listener.Queue.Value, resolved.Value, "atributo [OracleAQListener]");
        }
        else
        {
            resolved = await ReadFromCatalogAsync(connection, listener.Queue, cancellationToken).ConfigureAwait(false);
            LogResolved(listener.Queue.Value, resolved.Value, "catálogo do banco");
        }

        return _cache.GetOrAdd(listener.Queue, resolved);
    }

    private static async Task<OracleIdentifier> ReadFromCatalogAsync(
        OracleConnection connection, OracleIdentifier queue, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.BindByName = true;
        command.CommandText = CatalogQuery;
        command.Parameters.Add("queue_name", OracleDbType.Varchar2, queue.Name, ParameterDirection.Input);
        command.Parameters.Add("owner", OracleDbType.Varchar2, (object?)queue.Schema ?? DBNull.Value, ParameterDirection.Input);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            throw new OracleAQConfigurationException(
                $"A fila '{queue}' não foi encontrada em ALL_QUEUES. Verifique o nome/schema e o acesso do usuário, " +
                "ou informe o tipo com [OracleAQListener(\"FILA\", UdtType = \"TIPO\")].");
        }

        var payloadKind = reader.IsDBNull(0) ? string.Empty : reader.GetString(0);
        var objectType = reader.IsDBNull(1) ? null : reader.GetString(1);

        if (!string.Equals(payloadKind, "OBJECT", StringComparison.OrdinalIgnoreCase) || !OracleIdentifier.TryParse(objectType, out var udt))
        {
            throw new OracleAQConfigurationException(
                $"A fila '{queue}' não transporta um tipo objeto (payload: '{payloadKind}'). Apenas filas com payload UDT são suportadas.");
        }

        return udt;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Fila '{QueueName}' usa o tipo UDT '{UdtType}' (origem: {Source}).")]
    private partial void LogResolved(string queueName, string udtType, string source);
}

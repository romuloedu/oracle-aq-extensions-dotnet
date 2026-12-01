using System.Collections.Concurrent;
using System.Data;
using System.Globalization;
using System.Text;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Application.Options;
using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;
using SquareLabs.OracleAQ.Extensions.Domain.Models;
using SquareLabs.OracleAQ.Extensions.Domain.ValueObjects;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Mapping;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Strategies;

/// <summary>
/// Consome filas com payload UDT executando <c>DBMS_AQ.DEQUEUE</c> em PL/SQL e devolvendo cada atributo do objeto
/// como valor escalar. O driver nunca precisa resolver o UDT, o que contorna o erro
/// <c>PLS-00306 ... GET_TYPE_SHAPE</c> do Oracle 10g.
/// </summary>
/// <remarks>
/// Os atributos do tipo são descobertos uma vez por fila em <c>ALL_TYPE_ATTRS</c> e cruzados com as propriedades da
/// mensagem pelas mesmas regras do <see cref="UdtMapper"/>. Atributos sem propriedade correspondente não são lidos.
/// Tipos de atributo suportados: <c>NUMBER</c>/<c>INTEGER</c>/<c>FLOAT</c>, <c>VARCHAR2</c>/<c>CHAR</c> (e variantes
/// <c>N*</c>), <c>DATE</c> e <c>TIMESTAMP</c>.
/// </remarks>
/// <param name="options">Opções dos listeners.</param>
/// <param name="mapper">Mapeador do dicionário de atributos para a mensagem.</param>
/// <param name="logger">Logger do componente.</param>
internal sealed partial class PlSqlUdtDequeueStrategy(
    OracleAQListenerOptions options,
    IUdtMapper mapper,
    ILogger<PlSqlUdtDequeueStrategy> logger) : IDequeueStrategy
{
    private const int TextBufferSize = 4000;

    private const string AttributesQuery = """
        SELECT attr_name, attr_type_name
          FROM all_type_attrs
         WHERE type_name = :type_name
           AND owner = NVL(:owner, SYS_CONTEXT('USERENV', 'CURRENT_SCHEMA'))
         ORDER BY attr_no
        """;

    private readonly ConcurrentDictionary<OracleIdentifier, DequeuePlan> _plans = new();

    /// <summary>Atributo do UDT lido pelo dequeue e o parâmetro de saída que o recebe.</summary>
    /// <param name="Name">Nome do atributo no tipo Oracle.</param>
    /// <param name="DbType">Tipo do parâmetro de saída.</param>
    internal sealed record AttributeBinding(string Name, OracleDbType DbType);

    /// <summary>Script PL/SQL e atributos lidos para uma fila.</summary>
    /// <param name="Script">Bloco PL/SQL de dequeue.</param>
    /// <param name="Attributes">Atributos devolvidos, na ordem dos parâmetros <c>a0..aN</c>.</param>
    internal sealed record DequeuePlan(string Script, IReadOnlyList<AttributeBinding> Attributes);

    /// <inheritdoc />
    public async Task<object?> DequeueAsync(OracleConnection connection, ListenerDescriptor listener, CancellationToken cancellationToken)
    {
        var plan = await GetPlanAsync(connection, listener, cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.BindByName = true;
        command.CommandText = plan.Script;

        command.Parameters.Add("wait_seconds", OracleDbType.Int32, options.DequeueWaitSeconds, ParameterDirection.Input);
        command.Parameters.Add("queue_name", OracleDbType.Varchar2, listener.Queue.Value, ParameterDirection.Input);
        var dequeued = command.Parameters.Add("dequeued", OracleDbType.Int32, ParameterDirection.Output);

        var outputs = new List<OracleParameter>(plan.Attributes.Count);
        for (var i = 0; i < plan.Attributes.Count; i++)
        {
            var attribute = plan.Attributes[i];
            var name = $"a{i}";
            outputs.Add(attribute.DbType == OracleDbType.Varchar2
                ? command.Parameters.Add(name, OracleDbType.Varchar2, TextBufferSize, null, ParameterDirection.Output)
                : command.Parameters.Add(name, attribute.DbType, ParameterDirection.Output));
        }

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        if (Convert.ToInt32(dequeued.Value.ToString(), CultureInfo.InvariantCulture) == 0)
        {
            return null;
        }

        LogMessageReceived(listener.Queue.Value);

        var values = new Dictionary<string, object?>(plan.Attributes.Count, StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < plan.Attributes.Count; i++)
        {
            values[plan.Attributes[i].Name] = outputs[i].Value;
        }

        return mapper.Map(values, listener.MessageType);
    }

    /// <summary>
    /// Monta o bloco PL/SQL de dequeue para a fila a partir dos atributos mapeados.
    /// </summary>
    /// <param name="udtTypeName">Nome do tipo objeto (validado) usado como payload.</param>
    /// <param name="attributes">Atributos a devolver, na ordem dos parâmetros <c>a0..aN</c>.</param>
    /// <returns>O script PL/SQL.</returns>
    internal static string BuildScript(string udtTypeName, IReadOnlyList<AttributeBinding> attributes)
    {
        var assignments = new StringBuilder();
        for (var i = 0; i < attributes.Count; i++)
        {
            assignments.AppendLine(CultureInfo.InvariantCulture, $"    :a{i} := l_payload.\"{attributes[i].Name}\";");
        }

        return $"""
            DECLARE
                l_dequeue_options    DBMS_AQ.DEQUEUE_OPTIONS_T;
                l_message_properties DBMS_AQ.MESSAGE_PROPERTIES_T;
                l_message_id         RAW(16);
                l_payload            {udtTypeName};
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

            {assignments.ToString().TrimEnd()}
                :dequeued := 1;
            EXCEPTION
                WHEN OTHERS THEN
                    IF SQLCODE = -25228 THEN
                        :dequeued := 0;
                    ELSE
                        RAISE;
                    END IF;
            END;
            """;
    }

    /// <summary>
    /// Converte o tipo de um atributo Oracle no tipo do parâmetro de saída, ou <see langword="null"/> se não suportado.
    /// </summary>
    /// <param name="attributeTypeName">Valor de <c>ATTR_TYPE_NAME</c> em <c>ALL_TYPE_ATTRS</c>.</param>
    /// <returns>O <see cref="OracleDbType"/> correspondente.</returns>
    internal static OracleDbType? ToDbType(string attributeTypeName) => attributeTypeName.ToUpperInvariant() switch
    {
        "NUMBER" or "INTEGER" or "INT" or "SMALLINT" or "FLOAT" or "DECIMAL" or "NUMERIC" or "REAL" => OracleDbType.Decimal,
        "VARCHAR2" or "VARCHAR" or "CHAR" or "NVARCHAR2" or "NCHAR" => OracleDbType.Varchar2,
        "DATE" => OracleDbType.Date,
        var t when t.StartsWith("TIMESTAMP", StringComparison.Ordinal) => OracleDbType.TimeStamp,
        _ => null,
    };

    private async Task<DequeuePlan> GetPlanAsync(OracleConnection connection, ListenerDescriptor listener, CancellationToken cancellationToken)
    {
        if (_plans.TryGetValue(listener.Queue, out var cached))
        {
            return cached;
        }

        if (!options.TryGetUdtTypeName(listener.Queue, out var udtTypeName))
        {
            throw new OracleAQConfigurationException(
                $"A fila '{listener.Queue}' não possui UDT registrado. Use options.RegisterQueueUdt(\"{listener.Queue}\", \"TIPO_UDT\").");
        }

        var udt = OracleIdentifier.Parse(udtTypeName);
        var catalog = await ReadCatalogAsync(connection, udt, cancellationToken).ConfigureAwait(false);
        if (catalog.Count == 0)
        {
            throw new OracleAQConfigurationException(
                $"O tipo '{udt}' não foi encontrado em ALL_TYPE_ATTRS (verifique o nome, o schema e o privilégio de acesso ao tipo).");
        }

        var propertyKeys = MessagePropertyMap.For(listener.MessageType).Properties
            .SelectMany(p => p.Keys)
            .ToHashSet();

        var bindings = new List<AttributeBinding>();
        foreach (var (name, typeName) in catalog.Where(a => propertyKeys.Contains(MessagePropertyMap.Normalize(a.Name))))
        {
            if (name.Contains('"', StringComparison.Ordinal) || ToDbType(typeName) is not { } dbType)
            {
                LogAttributeSkipped(name, typeName, udt.Value);
                continue;
            }

            bindings.Add(new AttributeBinding(name, dbType));
        }

        if (bindings.Count == 0)
        {
            throw new OracleAQConfigurationException(
                $"Nenhum atributo do tipo '{udt}' corresponde às propriedades de '{listener.MessageType.Name}'. " +
                "Verifique os nomes ou use [OracleUdtProperty].");
        }

        var plan = new DequeuePlan(BuildScript(udt.Value, bindings), bindings);
        return _plans.GetOrAdd(listener.Queue, plan);
    }

    private static async Task<List<(string Name, string TypeName)>> ReadCatalogAsync(
        OracleConnection connection, OracleIdentifier udt, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.BindByName = true;
        command.CommandText = AttributesQuery;
        command.Parameters.Add("type_name", OracleDbType.Varchar2, udt.Name, ParameterDirection.Input);
        command.Parameters.Add("owner", OracleDbType.Varchar2, (object?)udt.Schema ?? DBNull.Value, ParameterDirection.Input);

        var attributes = new List<(string, string)>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            attributes.Add((reader.GetString(0), reader.GetString(1)));
        }

        return attributes;
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Mensagem UDT (dequeue PL/SQL) recebida da fila '{QueueName}'.")]
    private partial void LogMessageReceived(string queueName);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Atributo '{Attribute}' ({AttributeType}) do tipo '{UdtType}' ignorado: tipo não suportado pelo dequeue PL/SQL.")]
    private partial void LogAttributeSkipped(string attribute, string attributeType, string udtType);
}

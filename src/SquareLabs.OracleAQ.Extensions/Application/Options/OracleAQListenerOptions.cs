using SquareLabs.OracleAQ.Extensions.Domain.Enums;
using SquareLabs.OracleAQ.Extensions.Domain.ValueObjects;

namespace SquareLabs.OracleAQ.Extensions.Application.Options;

/// <summary>
/// Opções de configuração dos listeners Oracle AQ.
/// </summary>
public sealed class OracleAQListenerOptions
{
    private readonly Dictionary<string, string> _queueToUdtMap = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _rawJsonQueues = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Nome da connection string (seção <c>ConnectionStrings</c> da configuração). Padrão: <c>DefaultConnection</c>.
    /// </summary>
    public string ConnectionStringName { get; set; } = "DefaultConnection";

    /// <summary>
    /// Connection string explícita. Quando informada, tem precedência sobre <see cref="ConnectionStringName"/>.
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    /// Versão do Oracle com a qual a biblioteca deve ser compatível. Padrão: <see cref="OracleCompatibilityLevel.Oracle19c"/>.
    /// </summary>
    public OracleCompatibilityLevel CompatibilityLevel { get; set; } = OracleCompatibilityLevel.Oracle19c;

    /// <summary>
    /// Atalho legado para <see cref="CompatibilityLevel"/>: <see langword="true"/> equivale a
    /// <see cref="OracleCompatibilityLevel.Oracle10g"/>.
    /// </summary>
    [Obsolete("Use CompatibilityLevel = OracleCompatibilityLevel.Oracle10g.")]
    public bool UseOracle10gCompatibilityMode
    {
        get => CompatibilityLevel == OracleCompatibilityLevel.Oracle10g;
        set
        {
            if (value)
            {
                CompatibilityLevel = OracleCompatibilityLevel.Oracle10g;
            }
            else if (CompatibilityLevel == OracleCompatibilityLevel.Oracle10g)
            {
                CompatibilityLevel = OracleCompatibilityLevel.Oracle19c;
            }
        }
    }

    /// <summary>
    /// Tempo máximo, em segundos, que cada tentativa de dequeue aguarda uma mensagem antes de verificar o
    /// cancelamento da aplicação. Padrão: 5 segundos.
    /// </summary>
    public int DequeueWaitSeconds { get; set; } = 5;

    /// <summary>
    /// Intervalo de espera antes de reconectar/tentar novamente após uma falha. Padrão: 5 segundos.
    /// </summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Mapeamentos fila → tipo UDT registrados (chaves e valores em maiúsculas).
    /// </summary>
    public IReadOnlyDictionary<string, string> QueueToUdtMap => _queueToUdtMap;

    /// <summary>
    /// Registra o tipo UDT Oracle que trafega em uma fila.
    /// </summary>
    /// <param name="queueName">Nome da fila (opcionalmente <c>SCHEMA.FILA</c>).</param>
    /// <param name="udtTypeName">Nome do tipo UDT (opcionalmente <c>SCHEMA.TIPO</c>).</param>
    /// <returns>As próprias opções, para encadeamento.</returns>
    public OracleAQListenerOptions RegisterQueueUdt(string queueName, string udtTypeName)
    {
        _queueToUdtMap[OracleIdentifier.Parse(queueName).Value] = OracleIdentifier.Parse(udtTypeName).Value;
        return this;
    }

    /// <summary>
    /// Registra o tipo UDT Oracle de uma fila informando o schema do tipo separadamente.
    /// </summary>
    /// <param name="queueName">Nome da fila.</param>
    /// <param name="udtTypeName">Nome do tipo UDT, sem schema.</param>
    /// <param name="schemaOwner">Schema (owner) do tipo UDT.</param>
    /// <returns>As próprias opções, para encadeamento.</returns>
    public OracleAQListenerOptions RegisterQueueUdtWithSchema(string queueName, string udtTypeName, string schemaOwner)
        => RegisterQueueUdt(queueName, $"{schemaOwner}.{udtTypeName}");

    /// <summary>
    /// Declara que a fila possui payload <c>RAW</c> contendo JSON, independentemente da versão configurada em
    /// <see cref="CompatibilityLevel"/>.
    /// </summary>
    /// <param name="queueName">Nome da fila (opcionalmente <c>SCHEMA.FILA</c>).</param>
    /// <returns>As próprias opções, para encadeamento.</returns>
    public OracleAQListenerOptions RegisterRawJsonQueue(string queueName)
    {
        _rawJsonQueues.Add(OracleIdentifier.Parse(queueName).Value);
        return this;
    }

    /// <summary>
    /// Indica se a fila deve ser consumida como <c>RAW</c>/JSON.
    /// </summary>
    /// <param name="queue">A fila a verificar.</param>
    /// <returns><see langword="true"/> se a fila usa payload <c>RAW</c> com JSON.</returns>
    public bool UsesRawJson(OracleIdentifier queue)
        => CompatibilityLevel.RequiresRawJsonPayload() || _rawJsonQueues.Contains(queue.Value);

    /// <summary>
    /// Obtém o tipo UDT registrado para a fila.
    /// </summary>
    /// <param name="queue">A fila.</param>
    /// <param name="udtTypeName">O tipo UDT registrado, quando existe.</param>
    /// <returns><see langword="true"/> se existe mapeamento para a fila.</returns>
    public bool TryGetUdtTypeName(OracleIdentifier queue, out string udtTypeName)
    {
        if (_queueToUdtMap.TryGetValue(queue.Value, out var found))
        {
            udtTypeName = found;
            return true;
        }

        udtTypeName = string.Empty;
        return false;
    }
}

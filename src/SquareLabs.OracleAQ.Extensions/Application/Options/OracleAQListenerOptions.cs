using SquareLabs.OracleAQ.Extensions.Domain.Enums;
using SquareLabs.OracleAQ.Extensions.Domain.ValueObjects;

namespace SquareLabs.OracleAQ.Extensions.Application.Options;

/// <summary>
/// Opções de configuração dos listeners Oracle AQ.
/// </summary>
public sealed class OracleAQListenerOptions
{
    private readonly Dictionary<string, string> _queueToUdtMap = new(StringComparer.OrdinalIgnoreCase);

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
    /// Tempo máximo, em segundos, que cada tentativa de dequeue aguarda uma mensagem antes de verificar o
    /// cancelamento da aplicação. Padrão: 5 segundos.
    /// </summary>
    public int DequeueWaitSeconds { get; set; } = 5;

    /// <summary>
    /// Intervalo de espera antes de reconectar/tentar novamente após uma falha. Padrão: 5 segundos.
    /// </summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Mapeamentos fila → tipo UDT definidos explicitamente (chaves e valores em maiúsculas).
    /// </summary>
    public IReadOnlyDictionary<string, string> QueueToUdtMap => _queueToUdtMap;

    /// <summary>
    /// Define explicitamente o tipo UDT Oracle que trafega em uma fila, sobrepondo o atributo do listener e o catálogo
    /// do banco. Opcional: por padrão o tipo é descoberto automaticamente.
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

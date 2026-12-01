namespace SquareLabs.OracleAQ.Extensions.Domain.Attributes;

/// <summary>
/// Associa uma classe de listener à fila Oracle AQ que ela deve consumir.
/// </summary>
/// <remarks>
/// Toda classe que implementa <see cref="Interfaces.IOracleAQListener{TMessage}"/> precisa
/// ser decorada com este atributo para ser descoberta pela biblioteca.
/// </remarks>
/// <para>
/// O tipo UDT transportado pela fila é descoberto automaticamente no catálogo do banco. Use
/// <see cref="UdtType"/> apenas quando o usuário da aplicação não enxergar as views de catálogo da fila.
/// </para>
/// <example>
/// <code>
/// [OracleAQListener("FILA_PEDIDOS")]
/// public sealed class PedidoListener : IOracleAQListener&lt;PedidoMessage&gt; { /* ... */ }
/// </code>
/// </example>
/// <param name="queueName">Nome da fila Oracle AQ, opcionalmente qualificado com o schema (<c>OWNER.FILA</c>).</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class OracleAQListenerAttribute(string queueName) : Attribute
{
    /// <summary>
    /// Obtém o nome da fila Oracle AQ que será consumida.
    /// </summary>
    public string QueueName { get; } = queueName;

    /// <summary>
    /// Obtém ou define o tipo UDT (<c>TIPO</c> ou <c>SCHEMA.TIPO</c>) transportado pela fila. Opcional: quando omitido,
    /// o tipo é lido do catálogo do banco.
    /// </summary>
    public string? UdtType { get; set; }
}

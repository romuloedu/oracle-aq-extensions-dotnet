namespace SquareLabs.OracleAQ.Extensions.Domain.Attributes;

/// <summary>
/// Declara o tipo objeto (UDT) Oracle que a classe de mensagem representa. O source generator da biblioteca gera
/// a classe do driver ODP.NET (<c>IOracleCustomType</c> + factory) e a conversão para a mensagem.
/// </summary>
/// <remarks>
/// <para>
/// A classe deve ser de nível superior, com construtor sem parâmetros. As propriedades públicas com <c>set</c> são
/// mapeadas para os atributos do tipo pelo nome (<c>CdPedido</c> → <c>CD_PEDIDO</c>) ou por
/// <see cref="OracleUdtPropertyAttribute"/>.
/// </para>
/// <para>
/// Tipos de propriedade suportados: <see cref="string"/>, numéricos, <see cref="bool"/> (coluna <c>NUMBER</c> 0/1),
/// enums (valor numérico), <see cref="DateTime"/> e <see cref="DateTimeOffset"/>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// [OracleUdt("VENDAS.TIPO_PEDIDO")]
/// public class PedidoMessage
/// {
///     public int CdPedido { get; set; }      // CD_PEDIDO
///     public string? Cliente { get; set; }   // CLIENTE
/// }
/// </code>
/// </example>
/// <param name="udtTypeName">Nome do tipo Oracle, opcionalmente qualificado com o schema (<c>SCHEMA.TIPO</c>).</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class OracleUdtAttribute(string udtTypeName) : Attribute
{
    /// <summary>
    /// Obtém o nome do tipo objeto Oracle.
    /// </summary>
    public string UdtTypeName { get; } = udtTypeName;
}

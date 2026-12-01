using SquareLabs.OracleAQ.Extensions.Domain.Attributes;

namespace SquareLabs.OracleAQ.Extensions.Console.Models;

/// <summary>
/// Mensagem entregue ao listener. O atributo <see cref="OracleUdtAttribute"/> informa o tipo objeto Oracle;
/// a classe do driver (<c>PedidoMessageUdt</c>) é gerada automaticamente em tempo de compilação.
/// As propriedades casam com os atributos do tipo pelo nome: <c>CdPedido</c> → <c>CD_PEDIDO</c>.
/// </summary>
[OracleUdt("TIPO_PEDIDO")]
public class PedidoMessage
{
    public int CdPedido { get; set; }
    public string? Cliente { get; set; }
    public decimal? Valor { get; set; }
    public string? Status { get; set; }

    [OracleUdtProperty("DATA_EVENTO")]
    public DateTime? DataEvento { get; set; }
}

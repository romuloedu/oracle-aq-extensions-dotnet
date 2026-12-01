namespace SquareLabs.OracleAQ.Extensions.Console.Models;

/// <summary>
/// Mensagem entregue ao listener. As propriedades são preenchidas pelo nome
/// (ignorando maiúsculas e "_"), por exemplo <c>CD_PEDIDO</c> → <see cref="CdPedido"/>.
/// </summary>
public class PedidoMessage
{
    public int CdPedido { get; set; }
    public string? Cliente { get; set; }
    public decimal? Valor { get; set; }
    public string? Status { get; set; }
    public DateTime? DataEvento { get; set; }
}

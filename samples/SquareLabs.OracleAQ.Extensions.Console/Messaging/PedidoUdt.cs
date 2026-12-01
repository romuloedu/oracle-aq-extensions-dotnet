using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;

namespace SquareLabs.OracleAQ.Extensions.Console.Messaging;

/// <summary>
/// Classe do driver ODP.NET que representa o tipo Oracle <c>TIPO_PEDIDO</c>.
/// </summary>
[OracleCustomTypeMapping("TIPO_PEDIDO")]
public class PedidoUdt : IOracleCustomType
{
    [OracleObjectMapping("CD_PEDIDO")]
    public decimal? CdPedido { get; set; }

    [OracleObjectMapping("CLIENTE")]
    public string? Cliente { get; set; }

    [OracleObjectMapping("VALOR")]
    public decimal? Valor { get; set; }

    [OracleObjectMapping("STATUS")]
    public string? Status { get; set; }

    [OracleObjectMapping("DATA_EVENTO")]
    public DateTime? DataEvento { get; set; }

    public void ToCustomObject(OracleConnection con, object pUdt)
    {
        CdPedido = (decimal?)OracleUdt.GetValue(con, pUdt, "CD_PEDIDO");
        Cliente = (string?)OracleUdt.GetValue(con, pUdt, "CLIENTE");
        Valor = (decimal?)OracleUdt.GetValue(con, pUdt, "VALOR");
        Status = (string?)OracleUdt.GetValue(con, pUdt, "STATUS");
        DataEvento = (DateTime?)OracleUdt.GetValue(con, pUdt, "DATA_EVENTO");
    }

    public void FromCustomObject(OracleConnection con, object pUdt)
    {
        OracleUdt.SetValue(con, pUdt, "CD_PEDIDO", CdPedido);
        OracleUdt.SetValue(con, pUdt, "CLIENTE", Cliente);
        OracleUdt.SetValue(con, pUdt, "VALOR", Valor);
        OracleUdt.SetValue(con, pUdt, "STATUS", Status);
        OracleUdt.SetValue(con, pUdt, "DATA_EVENTO", DataEvento);
    }
}

/// <summary>Factory exigida pelo driver para criar instâncias de <see cref="PedidoUdt"/>.</summary>
public class PedidoUdtFactory : IOracleCustomTypeFactory
{
    public IOracleCustomType CreateObject() => new PedidoUdt();
}

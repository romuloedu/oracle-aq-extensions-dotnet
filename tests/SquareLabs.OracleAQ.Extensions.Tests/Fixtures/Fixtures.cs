using Oracle.ManagedDataAccess.Types;
using SquareLabs.OracleAQ.Extensions.Domain.Attributes;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;

namespace SquareLabs.OracleAQ.Extensions.Tests.Fixtures;

public class PedidoMessage
{
    public int? CdPedido { get; set; }
    public string? Descricao { get; set; }
    public decimal? Valor { get; set; }
    public DateTime? DataEvento { get; set; }
    public bool Ativo { get; set; }
}

public class PedidoComAtributoMessage
{
    [OracleUdtProperty("COD_ITEM")]
    public long Codigo { get; set; }

    [OracleUdtProperty("TXT")]
    public string? Texto { get; set; }
}

public class SemConstrutorMessage
{
    public SemConstrutorMessage(int valor) => Valor = valor;
    public int Valor { get; }
}

/// <summary>Imita a classe UDT (IOracleCustomType) entregue pelo driver.</summary>
public class PedidoUdt
{
    public OracleDecimal CdPedido { get; set; }
    public OracleString Descricao { get; set; }
    public decimal? Valor { get; set; }
    public DateTime? DataEvento { get; set; }
    public string? Ativo { get; set; }
}

public class ItemUdt
{
    [OracleObjectMapping("COD_ITEM")]
    public decimal? Cod { get; set; }

    [OracleObjectMapping("TXT")]
    public string? Descricao { get; set; }
}

[OracleAQListener("FILA_PEDIDOS")]
public sealed class PedidoListener : IOracleAQListener<PedidoMessage>
{
    public static List<PedidoMessage> Received { get; } = [];

    public Task HandleMessageAsync(PedidoMessage message, CancellationToken cancellationToken)
    {
        Received.Add(message);
        return Task.CompletedTask;
    }
}

[OracleAQListener("OWNER.FILA_ITENS", UdtType = "owner.tipo_item")]
public sealed class ItemListener : IOracleAQListener<PedidoComAtributoMessage>
{
    public Task HandleMessageAsync(PedidoComAtributoMessage message, CancellationToken cancellationToken)
        => Task.CompletedTask;
}

public sealed class ListenerSemAtributo : IOracleAQListener<PedidoMessage>
{
    public Task HandleMessageAsync(PedidoMessage message, CancellationToken cancellationToken) => Task.CompletedTask;
}

[OracleAQListener("FILA INVALIDA; DROP TABLE X")]
public sealed class ListenerFilaInvalida : IOracleAQListener<PedidoMessage>
{
    public Task HandleMessageAsync(PedidoMessage message, CancellationToken cancellationToken) => Task.CompletedTask;
}

[OracleAQListener("FILA_SEM_CTOR")]
public sealed class ListenerMensagemSemConstrutor : IOracleAQListener<SemConstrutorMessage>
{
    public Task HandleMessageAsync(SemConstrutorMessage message, CancellationToken cancellationToken) => Task.CompletedTask;
}

[OracleAQListener("FILA_DUPLA")]
public sealed class ListenerDuplo : IOracleAQListener<PedidoMessage>, IOracleAQListener<PedidoComAtributoMessage>
{
    public Task HandleMessageAsync(PedidoMessage message, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task HandleMessageAsync(PedidoComAtributoMessage message, CancellationToken cancellationToken) => Task.CompletedTask;
}

public interface IContador
{
    int Valor { get; set; }
}

public sealed class Contador : IContador
{
    public int Valor { get; set; }
}

[OracleAQListener("FILA_COM_DEPENDENCIA")]
public sealed class ListenerComDependencia(IContador contador) : IOracleAQListener<PedidoMessage>
{
    public static List<IContador> Instances { get; } = [];

    public Task HandleMessageAsync(PedidoMessage message, CancellationToken cancellationToken)
    {
        contador.Valor++;
        Instances.Add(contador);
        return Task.CompletedTask;
    }
}

[OracleAQListener("FILA_FALHA")]
public sealed class ListenerQueFalha : IOracleAQListener<PedidoMessage>
{
    public Task HandleMessageAsync(PedidoMessage message, CancellationToken cancellationToken)
        => throw new InvalidOperationException("falha do negócio");
}

[OracleAQListener("FILA_UDT_INVALIDO", UdtType = "tipo; drop")]
public sealed class ListenerUdtTypeInvalido : IOracleAQListener<PedidoMessage>
{
    public Task HandleMessageAsync(PedidoMessage message, CancellationToken cancellationToken) => Task.CompletedTask;
}

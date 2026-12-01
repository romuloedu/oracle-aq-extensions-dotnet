using SquareLabs.OracleAQ.Extensions.Domain.Attributes;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;

namespace SquareLabs.OracleAQ.Extensions.Tests.Fixtures;

[OracleUdt("VENDAS.TIPO_PEDIDO")]
public class PedidoMessage
{
    public int? CdPedido { get; set; }
    public string? Descricao { get; set; }
    public decimal? Valor { get; set; }
    public DateTime? DataEvento { get; set; }
    public bool Ativo { get; set; }
}

[OracleUdt("owner.tipo_item")]
public class PedidoComAtributoMessage
{
    [OracleUdtProperty("COD_ITEM")]
    public long Codigo { get; set; }

    [OracleUdtProperty("TXT")]
    public string? Texto { get; set; }
}

public enum Situacao
{
    Aberto = 1,
    Fechado = 2,
}

[OracleUdt("TIPO_VARIADO")]
public class TiposVariadosMessage
{
    public int Inteiro { get; set; }
    public byte? Pequeno { get; set; }
    public double Duplo { get; set; }
    public bool? Flag { get; set; }
    public Situacao Estado { get; set; }
    public Situacao? EstadoOpcional { get; set; }
    public DateTime Data { get; set; }
    public DateTimeOffset? Offset { get; set; }
    public DateTimeOffset OffsetObrigatorio { get; set; }
    public string Texto { get; set; } = string.Empty;
    public string? TextoOpcional { get; set; }
    public string XMLParserId { get; set; } = string.Empty;
    public string SomenteLeitura { get; } = "fixo";
    public static string Estatica { get; set; } = string.Empty;
}

public class SemConstrutorMessage
{
    public SemConstrutorMessage(int valor) => Valor = valor;
    public int Valor { get; }
}

public class MensagemSemUdt
{
    public string? Texto { get; set; }
}

[OracleAQListener("FILA_PEDIDOS")]
public sealed class PedidoListener : IOracleAQListener<PedidoMessage>
{
    public Task HandleMessageAsync(PedidoMessage message, CancellationToken cancellationToken) => Task.CompletedTask;
}

[OracleAQListener("OWNER.FILA_ITENS")]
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

[OracleAQListener("FILA_SEM_UDT")]
public sealed class ListenerMensagemSemUdt : IOracleAQListener<MensagemSemUdt>
{
    public Task HandleMessageAsync(MensagemSemUdt message, CancellationToken cancellationToken) => Task.CompletedTask;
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

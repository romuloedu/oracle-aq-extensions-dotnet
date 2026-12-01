using SquareLabs.OracleAQ.Extensions.Application.Services;
using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;
using SquareLabs.OracleAQ.Extensions.Tests.Fixtures;

namespace SquareLabs.OracleAQ.Extensions.Tests.Application;

public class ListenerDiscoveryTests
{
    [Fact]
    public void DiscoverTypes_DeveCriarDescritorComFilaEMensagem()
    {
        var result = ListenerDiscovery.DiscoverTypes([typeof(PedidoListener), typeof(ItemListener), typeof(PedidoMessage)]);

        result.Should().HaveCount(2);
        var pedido = result.Single(d => d.ListenerType == typeof(PedidoListener));
        pedido.MessageType.Should().Be<PedidoMessage>();
        pedido.Queue.Value.Should().Be("FILA_PEDIDOS");

        var item = result.Single(d => d.ListenerType == typeof(ItemListener));
        item.Queue.Schema.Should().Be("OWNER");
        item.DisplayName.Should().Contain("ItemListener").And.Contain("OWNER.FILA_ITENS");
    }

    [Fact]
    public void DiscoverTypes_DeveLerOTipoUdtDaMensagem()
    {
        var result = ListenerDiscovery.DiscoverTypes([typeof(PedidoListener), typeof(ItemListener)]);

        result.Single(d => d.ListenerType == typeof(PedidoListener)).UdtType.Value.Should().Be("VENDAS.TIPO_PEDIDO");
        result.Single(d => d.ListenerType == typeof(ItemListener)).UdtType.Value.Should().Be("OWNER.TIPO_ITEM");
    }

    [Fact]
    public void DiscoverTypes_DeveIgnorarTiposQueNaoSaoListeners()
        => ListenerDiscovery.DiscoverTypes([typeof(string), typeof(PedidoMessage)]).Should().BeEmpty();

    [Theory]
    [InlineData(typeof(ListenerSemAtributo), "OracleAQListener")]
    [InlineData(typeof(ListenerFilaInvalida), "identificador Oracle")]
    [InlineData(typeof(ListenerMensagemSemUdt), "OracleUdt")]
    [InlineData(typeof(ListenerMensagemSemConstrutor), "construtor")]
    [InlineData(typeof(ListenerDuplo), "exatamente uma vez")]
    public void DiscoverTypes_DeveFalharComMensagemClaraParaListenersInvalidos(Type listener, string trecho)
    {
        var act = () => ListenerDiscovery.DiscoverTypes([listener]);

        act.Should().Throw<OracleAQConfigurationException>().WithMessage($"*{trecho}*");
    }

    [Fact]
    public void Discover_DeveVarrerAssemblies()
    {
        // O assembly de testes contém listeners inválidos de propósito, portanto deve falhar.
        var act = () => ListenerDiscovery.Discover([typeof(PedidoListener).Assembly]);

        act.Should().Throw<OracleAQConfigurationException>();
    }

    [Fact]
    public void Discover_DeveEncontrarListenersEmAssemblyValido()
    {
        var result = ListenerDiscovery.Discover([typeof(ListenerDiscovery).Assembly]);

        result.Should().BeEmpty("a biblioteca não define listeners próprios");
    }
}

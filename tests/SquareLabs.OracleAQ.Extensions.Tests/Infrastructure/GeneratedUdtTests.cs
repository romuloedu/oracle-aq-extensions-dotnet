using System.Reflection;
using Oracle.ManagedDataAccess.Types;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Strategies;
using SquareLabs.OracleAQ.Extensions.Tests.Fixtures;

namespace SquareLabs.OracleAQ.Extensions.Tests.Infrastructure;

/// <summary>Testa as classes geradas pelo source generator para os fixtures de teste.</summary>
public class GeneratedUdtTests
{
    [Fact]
    public void ClasseGerada_DeveSerMapeadaParaOTipoOracleEImplementarOsContratos()
    {
        var udt = new PedidoMessageUdt();

        udt.Should().BeAssignableTo<IOracleCustomType>().And.BeAssignableTo<IOracleCustomTypeFactory>().And.BeAssignableTo<IOracleUdtPayload>();
        typeof(PedidoMessageUdt).GetCustomAttribute<OracleCustomTypeMappingAttribute>()!.UdtTypeName.Should().Be("VENDAS.TIPO_PEDIDO");
        udt.CreateObject().Should().BeOfType<PedidoMessageUdt>().And.NotBeSameAs(udt);
    }

    [Theory]
    [InlineData(nameof(PedidoMessageUdt.CdPedido), "CD_PEDIDO")]
    [InlineData(nameof(PedidoMessageUdt.DataEvento), "DATA_EVENTO")]
    public void ClasseGerada_DeveDerivarONomeDoCampoDoNomeDaPropriedade(string property, string field)
        => typeof(PedidoMessageUdt).GetProperty(property)!.GetCustomAttribute<OracleObjectMappingAttribute>()!.AttributeName.Should().Be(field);

    [Fact]
    public void ClasseGerada_DeveRespeitarOracleUdtPropertyEManterONomeDoTipoSemCaixaAlta()
    {
        typeof(PedidoComAtributoMessageUdt).GetProperty("Codigo")!.GetCustomAttribute<OracleObjectMappingAttribute>()!.AttributeName.Should().Be("COD_ITEM");
        typeof(PedidoComAtributoMessageUdt).GetProperty("Texto")!.GetCustomAttribute<OracleObjectMappingAttribute>()!.AttributeName.Should().Be("TXT");
        typeof(PedidoComAtributoMessageUdt).GetCustomAttribute<OracleCustomTypeMappingAttribute>()!.UdtTypeName.Should().Be("owner.tipo_item");
    }

    [Fact]
    public void ToMessage_DeveConverterOsAtributosParaAMensagem()
    {
        var udt = new PedidoMessageUdt
        {
            CdPedido = 42m,
            Descricao = "Teclado",
            Valor = 19.9m,
            DataEvento = new DateTime(2026, 1, 2, 3, 4, 5),
            Ativo = 1m,
        };

        var message = udt.ToMessage().Should().BeOfType<PedidoMessage>().Subject;

        message.CdPedido.Should().Be(42);
        message.Descricao.Should().Be("Teclado");
        message.Valor.Should().Be(19.9m);
        message.DataEvento.Should().Be(new DateTime(2026, 1, 2, 3, 4, 5));
        message.Ativo.Should().BeTrue();
    }

    [Fact]
    public void ToMessage_DevePreservarNulosEUsarDefaultParaTiposNaoNulaveis()
    {
        var message = (PedidoMessage)new PedidoMessageUdt().ToMessage();

        message.CdPedido.Should().BeNull();
        message.Descricao.Should().BeNull();
        message.Valor.Should().BeNull();
        message.DataEvento.Should().BeNull();
        message.Ativo.Should().BeFalse();
    }

    [Fact]
    public void ToMessage_DeveCobrirTodosOsTiposSuportados()
    {
        var instante = new DateTime(2026, 5, 6, 7, 8, 9);
        var udt = new TiposVariadosMessageUdt
        {
            Inteiro = 7m,
            Pequeno = 3m,
            Duplo = 2.5m,
            Flag = 0m,
            Estado = 2m,
            EstadoOpcional = 1m,
            Data = instante,
            Offset = instante,
            OffsetObrigatorio = instante,
            Texto = "t",
            TextoOpcional = null,
            XMLParserId = "x",
        };

        var message = (TiposVariadosMessage)udt.ToMessage();

        message.Inteiro.Should().Be(7);
        message.Pequeno.Should().Be(3);
        message.Duplo.Should().Be(2.5);
        message.Flag.Should().BeFalse();
        message.Estado.Should().Be(Situacao.Fechado);
        message.EstadoOpcional.Should().Be(Situacao.Aberto);
        message.Data.Should().Be(instante);
        message.Offset.Should().Be(new DateTimeOffset(instante));
        message.OffsetObrigatorio.Should().Be(new DateTimeOffset(instante));
        message.Texto.Should().Be("t");
        message.TextoOpcional.Should().BeNull();
        message.XMLParserId.Should().Be("x");
    }

    [Fact]
    public void ToMessage_DeveUsarValoresPadraoParaAtributosNulos()
    {
        var message = (TiposVariadosMessage)new TiposVariadosMessageUdt().ToMessage();

        message.Inteiro.Should().Be(0);
        message.Pequeno.Should().BeNull();
        message.Flag.Should().BeNull();
        message.EstadoOpcional.Should().BeNull();
        message.Data.Should().Be(default);
        message.Offset.Should().BeNull();
        message.Texto.Should().BeEmpty();
    }

    [Fact]
    public void ClasseGerada_DeveDerivarCamposComSiglasEIgnorarSomenteLeituraEEstaticas()
    {
        typeof(TiposVariadosMessageUdt).GetProperty("XMLParserId")!.GetCustomAttribute<OracleObjectMappingAttribute>()!.AttributeName.Should().Be("XML_PARSER_ID");
        typeof(TiposVariadosMessageUdt).GetProperty("SomenteLeitura").Should().BeNull();
        typeof(TiposVariadosMessageUdt).GetProperty("Estatica").Should().BeNull();
    }

    [Fact]
    public void ToMessage_ComValorForaDoIntervalo_DeveLancarOverflow()
    {
        var udt = new PedidoMessageUdt { CdPedido = 99999999999m };

        var act = () => udt.ToMessage();

        act.Should().Throw<OverflowException>();
    }

    [Fact]
    public void Dequeue_DeveRejeitarPayloadQueNaoSejaClasseGerada()
    {
        var convert = typeof(NativeUdtDequeueStrategy).GetMethod("Convert", BindingFlags.NonPublic | BindingFlags.Static)!;
        var listener = SquareLabs.OracleAQ.Extensions.Application.Services.ListenerDiscovery.Describe(typeof(PedidoListener));

        var act = () => convert.Invoke(null, ["não sou UDT", listener]);

        act.Should().Throw<TargetInvocationException>().WithInnerException<SquareLabs.OracleAQ.Extensions.Domain.Exceptions.MessageMappingException>();
    }
}

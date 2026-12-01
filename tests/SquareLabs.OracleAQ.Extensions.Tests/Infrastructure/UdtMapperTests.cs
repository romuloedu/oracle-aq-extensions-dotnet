using Oracle.ManagedDataAccess.Types;
using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Mapping;
using SquareLabs.OracleAQ.Extensions.Tests.Fixtures;

namespace SquareLabs.OracleAQ.Extensions.Tests.Infrastructure;

public class UdtMapperTests
{
    private readonly UdtMapper _mapper = new();

    [Fact]
    public void Map_DeveConverterTiposOracleEPrimitivos()
    {
        var udt = new PedidoUdt
        {
            CdPedido = new OracleDecimal(42),
            Descricao = new OracleString("Teclado"),
            Valor = 19.9m,
            DataEvento = new DateTime(2026, 1, 2, 3, 4, 5),
            Ativo = "S",
        };

        var message = _mapper.Map<PedidoMessage>(udt);

        message.CdPedido.Should().Be(42);
        message.Descricao.Should().Be("Teclado");
        message.Valor.Should().Be(19.9m);
        message.DataEvento.Should().Be(new DateTime(2026, 1, 2, 3, 4, 5));
        message.Ativo.Should().BeTrue();
    }

    [Fact]
    public void Map_DeveTratarValoresNulosDoOracle()
    {
        var udt = new PedidoUdt { CdPedido = OracleDecimal.Null, Descricao = OracleString.Null };

        var message = _mapper.Map<PedidoMessage>(udt);

        message.CdPedido.Should().BeNull();
        message.Descricao.Should().BeNull();
        message.Ativo.Should().BeFalse();
    }

    [Fact]
    public void Map_DeveCasarPorOracleObjectMappingEOracleUdtProperty()
    {
        var message = _mapper.Map<PedidoComAtributoMessage>(new ItemUdt { Cod = 7, Descricao = "item" });

        message.Codigo.Should().Be(7);
        message.Texto.Should().Be("item");
    }

    [Fact]
    public void Map_DeveAceitarDicionarioDeAtributosDoDequeuePlSql()
    {
        var atributos = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["CD_PEDIDO"] = new OracleDecimal(9),
            ["DESCRICAO"] = new OracleString("Mouse"),
            ["DATA_EVENTO"] = new OracleTimeStamp(new DateTime(2026, 2, 3)),
            ["VALOR"] = OracleDecimal.Null,
            ["ATIVO"] = new OracleString("N"),
        };

        var message = _mapper.Map<PedidoMessage>(atributos);

        message.CdPedido.Should().Be(9);
        message.Descricao.Should().Be("Mouse");
        message.DataEvento.Should().Be(new DateTime(2026, 2, 3));
        message.Valor.Should().BeNull();
        message.Ativo.Should().BeFalse();
    }

    [Fact]
    public void Map_DeveCasarAtributoDoDicionarioPorOracleUdtProperty()
    {
        var atributos = new Dictionary<string, object?> { ["COD_ITEM"] = new OracleDecimal(3), ["TXT"] = new OracleString("t") };

        var message = _mapper.Map<PedidoComAtributoMessage>(atributos);

        message.Codigo.Should().Be(3);
        message.Texto.Should().Be("t");
    }

    [Fact]
    public void Map_NaoGenerico_DeveRetornarOTipoSolicitado()
        => _mapper.Map(new PedidoUdt(), typeof(PedidoMessage)).Should().BeOfType<PedidoMessage>();

    [Fact]
    public void Map_DeveFalharComMessageMappingExceptionQuandoConversaoImpossivel()
    {
        var udt = new PedidoUdt { Ativo = "talvez" };

        var act = () => _mapper.Map<PedidoMessage>(udt);

        act.Should().Throw<MessageMappingException>().WithMessage("*Ativo*");
    }

    [Fact]
    public void Map_DeveRejeitarPayloadNulo()
        => ((Action)(() => _mapper.Map<PedidoMessage>(null!))).Should().Throw<ArgumentNullException>();
}

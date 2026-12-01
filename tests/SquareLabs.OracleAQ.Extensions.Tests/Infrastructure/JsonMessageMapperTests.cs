using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Mapping;
using SquareLabs.OracleAQ.Extensions.Tests.Fixtures;

namespace SquareLabs.OracleAQ.Extensions.Tests.Infrastructure;

public class JsonMessageMapperTests
{
    private readonly JsonMessageMapper _mapper = new();

    [Theory]
    [InlineData("""{"cdPedido":10,"descricao":"A","valor":1.5,"dataEvento":"2026-03-04T05:06:07","ativo":true}""")]
    [InlineData("""{"CD_PEDIDO":"10","DESCRICAO":"A","VALOR":"1.5","DATA_EVENTO":"2026-03-04T05:06:07","ATIVO":"S"}""")]
    [InlineData("""{"CdPedido":10,"Descricao":"A","Valor":1.5,"DataEvento":"2026-03-04T05:06:07","Ativo":1}""")]
    public void Map_DeveAceitarCamelPascalESnakeCase(string json)
    {
        var message = (PedidoMessage)_mapper.Map(json, typeof(PedidoMessage));

        message.CdPedido.Should().Be(10);
        message.Descricao.Should().Be("A");
        message.Valor.Should().Be(1.5m);
        message.DataEvento.Should().Be(new DateTime(2026, 3, 4, 5, 6, 7));
        message.Ativo.Should().BeTrue();
    }

    [Fact]
    public void Map_DeveRespeitarOracleUdtProperty()
    {
        var message = (PedidoComAtributoMessage)_mapper.Map("""{"cod_item":5,"txt":"x"}""", typeof(PedidoComAtributoMessage));

        message.Codigo.Should().Be(5);
        message.Texto.Should().Be("x");
    }

    [Fact]
    public void Map_DevePermitirNulosEIgnorarCamposDesconhecidos()
    {
        var message = (PedidoMessage)_mapper.Map("""{"cdPedido":1,"descricao":null,"outro":"x"}""", typeof(PedidoMessage));

        message.CdPedido.Should().Be(1);
        message.Descricao.Should().BeNull();
    }

    [Theory]
    [InlineData("{ invalido")]
    [InlineData("[1,2]")]
    [InlineData("""{"nada":"casa"}""")]
    [InlineData("""{"cdPedido":"abc"}""")]
    public void Map_DeveFalharComMessageMappingException(string json)
    {
        var act = () => _mapper.Map(json, typeof(PedidoMessage));

        act.Should().Throw<MessageMappingException>();
    }

    [Fact]
    public void Map_DeveRejeitarJsonVazio()
        => ((Action)(() => _mapper.Map(" ", typeof(PedidoMessage)))).Should().Throw<ArgumentException>();
}

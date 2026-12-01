using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;
using SquareLabs.OracleAQ.Extensions.Domain.ValueObjects;

namespace SquareLabs.OracleAQ.Extensions.Tests.Domain;

public class OracleIdentifierTests
{
    [Theory]
    [InlineData("fila_pedidos", "FILA_PEDIDOS", null, "FILA_PEDIDOS")]
    [InlineData("  owner.fila$1  ", "OWNER.FILA$1", "OWNER", "FILA$1")]
    [InlineData("TB#AQ", "TB#AQ", null, "TB#AQ")]
    public void Parse_DeveNormalizarEExtrairPartes(string input, string value, string? schema, string name)
    {
        var id = OracleIdentifier.Parse(input);

        id.Value.Should().Be(value);
        id.Schema.Should().Be(schema);
        id.Name.Should().Be(name);
        id.ToString().Should().Be(value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1FILA")]
    [InlineData("FILA; DROP TABLE X")]
    [InlineData("A.B.C")]
    [InlineData("FILA-1")]
    [InlineData("'FILA'")]
    public void Parse_DeveRejeitarIdentificadoresInvalidos(string? input)
    {
        var act = () => OracleIdentifier.Parse(input);

        act.Should().Throw<OracleAQConfigurationException>();
        OracleIdentifier.TryParse(input, out _).Should().BeFalse();
    }

    [Fact]
    public void Equals_DeveIgnorarCaixa()
        => OracleIdentifier.Parse("fila").Should().Be(OracleIdentifier.Parse("FILA"));

    [Fact]
    public void Parse_DeveRejeitarPartesMaioresQue128()
        => OracleIdentifier.TryParse("A" + new string('B', 128), out _).Should().BeFalse();
}

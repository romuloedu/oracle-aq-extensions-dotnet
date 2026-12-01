using System.Text.Json;
using Oracle.ManagedDataAccess.Types;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Mapping;

namespace SquareLabs.OracleAQ.Extensions.Tests.Infrastructure;

public class ValueConverterTests
{
    public enum Cor { Vermelho = 1, Azul = 2 }

    [Fact]
    public void Convert_DeveRetornarDefaultParaNuloEmTipoNaoNulavel()
    {
        ValueConverter.Convert(null, typeof(int)).Should().Be(0);
        ValueConverter.Convert(DBNull.Value, typeof(int?)).Should().BeNull();
        ValueConverter.Convert(null, typeof(string)).Should().BeNull();
    }

    [Theory]
    [InlineData("Azul", Cor.Azul)]
    [InlineData("vermelho", Cor.Vermelho)]
    [InlineData(2, Cor.Azul)]
    public void Convert_DeveConverterEnums(object value, Cor expected)
        => ValueConverter.Convert(value, typeof(Cor)).Should().Be(expected);

    [Theory]
    [InlineData("S", true)]
    [InlineData("n", false)]
    [InlineData("true", true)]
    [InlineData(0, false)]
    [InlineData(2, true)]
    public void Convert_DeveConverterBooleanos(object value, bool expected)
        => ValueConverter.Convert(value, typeof(bool)).Should().Be(expected);

    [Fact]
    public void Convert_DeveConverterGuidDataENumeros()
    {
        var guid = Guid.NewGuid();
        ValueConverter.Convert(guid.ToString(), typeof(Guid)).Should().Be(guid);
        ValueConverter.Convert("2026-05-06T07:08:09", typeof(DateTime)).Should().Be(new DateTime(2026, 5, 6, 7, 8, 9));
        ValueConverter.Convert(12.0m, typeof(long)).Should().Be(12L);
        ValueConverter.Convert(5, typeof(string)).Should().Be("5");
    }

    [Fact]
    public void Convert_DeveDesembrulharTiposOracle()
    {
        ValueConverter.Convert(new OracleDecimal(3.5m), typeof(decimal)).Should().Be(3.5m);
        ValueConverter.Convert(new OracleString("x"), typeof(string)).Should().Be("x");
        ValueConverter.Convert(OracleDecimal.Null, typeof(int?)).Should().BeNull();
        ValueConverter.Convert(new OracleTimeStamp(new DateTime(2026, 1, 1)), typeof(DateTime)).Should().Be(new DateTime(2026, 1, 1));
    }

    [Fact]
    public void Convert_DeveLancarParaValorInconvertivel()
        => ((Action)(() => ValueConverter.Convert("abc", typeof(int)))).Should().Throw<FormatException>();

    [Fact]
    public void FromJson_DeveProduzirValoresClr()
    {
        using var doc = JsonDocument.Parse("""{"s":"a","n":1.5,"t":true,"f":false,"z":null,"o":{"x":1}}""");
        var root = doc.RootElement;

        ValueConverter.FromJson(root.GetProperty("s")).Should().Be("a");
        ValueConverter.FromJson(root.GetProperty("n")).Should().Be(1.5m);
        ValueConverter.FromJson(root.GetProperty("t")).Should().Be(true);
        ValueConverter.FromJson(root.GetProperty("f")).Should().Be(false);
        ValueConverter.FromJson(root.GetProperty("z")).Should().BeNull();
        ValueConverter.FromJson(root.GetProperty("o")).Should().BeOfType<JsonElement>();
    }
}

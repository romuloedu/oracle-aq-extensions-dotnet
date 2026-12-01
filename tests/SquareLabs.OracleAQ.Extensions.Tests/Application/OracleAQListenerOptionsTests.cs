using SquareLabs.OracleAQ.Extensions.Application.Options;
using SquareLabs.OracleAQ.Extensions.Domain.Enums;
using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;
using SquareLabs.OracleAQ.Extensions.Domain.ValueObjects;

namespace SquareLabs.OracleAQ.Extensions.Tests.Application;

public class OracleAQListenerOptionsTests
{
    [Fact]
    public void Defaults_DevemApontarParaOracle19c()
    {
        var options = new OracleAQListenerOptions();

        options.CompatibilityLevel.Should().Be(OracleCompatibilityLevel.Oracle19c);
        options.ConnectionStringName.Should().Be("DefaultConnection");
        options.DequeueWaitSeconds.Should().Be(5);
        options.RetryDelay.Should().Be(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void RegisterQueueUdt_DeveNormalizarParaMaiusculas()
    {
        var options = new OracleAQListenerOptions();

        options.RegisterQueueUdt("fila_x", "tipo_x");

        options.QueueToUdtMap.Should().ContainSingle().Which.Should().Be(new KeyValuePair<string, string>("FILA_X", "TIPO_X"));
        options.TryGetUdtTypeName(OracleIdentifier.Parse("Fila_X"), out var udt).Should().BeTrue();
        udt.Should().Be("TIPO_X");
    }

    [Fact]
    public void RegisterQueueUdtWithSchema_DeveQualificarOTipo()
    {
        var options = new OracleAQListenerOptions().RegisterQueueUdtWithSchema("fila", "tipo", "dono");

        options.QueueToUdtMap["FILA"].Should().Be("DONO.TIPO");
    }

    [Fact]
    public void RegisterQueueUdt_DeveRejeitarIdentificadorInvalido()
    {
        var act = () => new OracleAQListenerOptions().RegisterQueueUdt("fila; drop", "tipo");

        act.Should().Throw<OracleAQConfigurationException>();
    }

    [Fact]
    public void TryGetUdtTypeName_DeveRetornarFalsoParaFilaNaoRegistrada()
        => new OracleAQListenerOptions().TryGetUdtTypeName(OracleIdentifier.Parse("X"), out _).Should().BeFalse();

    [Fact]
    public void Validator_DeveAceitarOpcoesPadrao()
        => new OracleAQListenerOptionsValidator().Validate(null, new OracleAQListenerOptions()).Succeeded.Should().BeTrue();

    [Fact]
    public void Validator_DeveReportarTodasAsFalhas()
    {
        var options = new OracleAQListenerOptions
        {
            ConnectionStringName = " ",
            CompatibilityLevel = (OracleCompatibilityLevel)99,
            DequeueWaitSeconds = 0,
            RetryDelay = TimeSpan.FromSeconds(-1),
        };

        var result = new OracleAQListenerOptionsValidator().Validate(null, options);

        result.Failed.Should().BeTrue();
        result.Failures.Should().HaveCount(4);
    }

    [Fact]
    public void Validator_DeveAceitarConnectionStringExplicitaSemNome()
    {
        var options = new OracleAQListenerOptions { ConnectionStringName = "", ConnectionString = "Data Source=x" };

        new OracleAQListenerOptionsValidator().Validate(null, options).Succeeded.Should().BeTrue();
    }
}

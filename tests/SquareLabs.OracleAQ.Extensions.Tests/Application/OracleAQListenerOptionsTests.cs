using SquareLabs.OracleAQ.Extensions.Application.Options;

namespace SquareLabs.OracleAQ.Extensions.Tests.Application;

public class OracleAQListenerOptionsTests
{
    [Fact]
    public void Defaults_DevemSerSensatos()
    {
        var options = new OracleAQListenerOptions();

        options.ConnectionStringName.Should().Be("DefaultConnection");
        options.ConnectionString.Should().BeNull();
        options.DequeueWaitSeconds.Should().Be(5);
        options.RetryDelay.Should().Be(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void Validator_DeveAceitarOpcoesPadrao()
        => new OracleAQListenerOptionsValidator().Validate(null, new OracleAQListenerOptions()).Succeeded.Should().BeTrue();

    [Fact]
    public void Validator_DeveReportarTodasAsFalhas()
    {
        var options = new OracleAQListenerOptions
        {
            ConnectionStringName = " ",
            DequeueWaitSeconds = 0,
            RetryDelay = TimeSpan.FromSeconds(-1),
        };

        var result = new OracleAQListenerOptionsValidator().Validate(null, options);

        result.Failed.Should().BeTrue();
        result.Failures.Should().HaveCount(3);
    }

    [Fact]
    public void Validator_DeveAceitarConnectionStringExplicitaSemNome()
    {
        var options = new OracleAQListenerOptions { ConnectionStringName = "", ConnectionString = "Data Source=x" };

        new OracleAQListenerOptionsValidator().Validate(null, options).Succeeded.Should().BeTrue();
    }
}

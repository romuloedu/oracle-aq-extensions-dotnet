using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Application.Options;
using SquareLabs.OracleAQ.Extensions.Application.Services;
using SquareLabs.OracleAQ.Extensions.Domain.Enums;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Mapping;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Strategies;
using SquareLabs.OracleAQ.Extensions.Tests.Fixtures;

namespace SquareLabs.OracleAQ.Extensions.Tests.Infrastructure;

public class DequeueStrategyFactoryTests
{
    private static DequeueStrategyFactory Build(OracleAQListenerOptions options)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(options);
        services.AddSingleton<IUdtMapper, UdtMapper>();
        services.AddSingleton<IJsonMessageMapper, JsonMessageMapper>();
        services.AddSingleton<NativeUdtDequeueStrategy>();
        services.AddSingleton<RawJsonDequeueStrategy>();
        var provider = services.BuildServiceProvider();
        return new DequeueStrategyFactory(options, provider);
    }

    [Theory]
    [InlineData(OracleCompatibilityLevel.Oracle10g, typeof(RawJsonDequeueStrategy))]
    [InlineData(OracleCompatibilityLevel.Oracle11g, typeof(NativeUdtDequeueStrategy))]
    [InlineData(OracleCompatibilityLevel.Oracle12c, typeof(NativeUdtDequeueStrategy))]
    [InlineData(OracleCompatibilityLevel.Oracle18c, typeof(NativeUdtDequeueStrategy))]
    [InlineData(OracleCompatibilityLevel.Oracle19c, typeof(NativeUdtDequeueStrategy))]
    public void Create_DeveEscolherEstrategiaPelaVersao(OracleCompatibilityLevel level, Type expected)
    {
        var factory = Build(new OracleAQListenerOptions { CompatibilityLevel = level });

        factory.Create(ListenerDiscovery.Describe(typeof(PedidoListener))).Should().BeOfType(expected);
    }

    [Fact]
    public void Create_DeveUsarRawJsonParaFilaDeclaradaMesmoEm19c()
    {
        var options = new OracleAQListenerOptions().RegisterRawJsonQueue("FILA_PEDIDOS");
        var factory = Build(options);

        factory.Create(ListenerDiscovery.Describe(typeof(PedidoListener))).Should().BeOfType<RawJsonDequeueStrategy>();
        factory.Create(ListenerDiscovery.Describe(typeof(ItemListener))).Should().BeOfType<NativeUdtDequeueStrategy>();
    }

    [Fact]
    public void ScriptRawJson_DeveUsarApenasVariaveisDeBindEDBMS_AQ()
    {
        var script = RawJsonDequeueStrategy.DequeueScript;

        script.Should().Contain(":wait_seconds").And.Contain(":queue_name")
            .And.Contain(":payload_output").And.Contain(":dequeued")
            .And.Contain("DBMS_AQ.DEQUEUE").And.Contain("-25228");
    }

    [Fact]
    public async Task NativeUdt_DeveExigirUdtRegistrado()
    {
        var strategy = new NativeUdtDequeueStrategy(new OracleAQListenerOptions(), new UdtMapper(), Microsoft.Extensions.Logging.Abstractions.NullLogger<NativeUdtDequeueStrategy>.Instance);

        var act = () => strategy.DequeueAsync(null!, ListenerDiscovery.Describe(typeof(PedidoListener)), CancellationToken.None);

        await act.Should().ThrowAsync<SquareLabs.OracleAQ.Extensions.Domain.Exceptions.OracleAQConfigurationException>().WithMessage("*RegisterQueueUdt*");
    }
}

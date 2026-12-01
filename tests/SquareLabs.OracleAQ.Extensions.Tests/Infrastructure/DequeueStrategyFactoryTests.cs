using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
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
        services.AddSingleton<NativeUdtDequeueStrategy>();
        services.AddSingleton<PlSqlUdtDequeueStrategy>();
        var provider = services.BuildServiceProvider();
        return new DequeueStrategyFactory(options, provider);
    }

    [Theory]
    [InlineData(OracleCompatibilityLevel.Oracle10g, typeof(PlSqlUdtDequeueStrategy))]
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
    public void BuildScript_DeveDequeuearOTipoELerCadaAtributoPorBind()
    {
        var script = PlSqlUdtDequeueStrategy.BuildScript("VENDAS.TIPO_PEDIDO",
        [
            new PlSqlUdtDequeueStrategy.AttributeBinding("CD_PEDIDO", OracleDbType.Decimal),
            new PlSqlUdtDequeueStrategy.AttributeBinding("CLIENTE", OracleDbType.Varchar2),
        ]);

        script.Should().Contain("l_payload            VENDAS.TIPO_PEDIDO;")
            .And.Contain(":wait_seconds").And.Contain(":queue_name").And.Contain(":dequeued")
            .And.Contain("DBMS_AQ.DEQUEUE").And.Contain("-25228")
            .And.Contain(":a0 := l_payload.\"CD_PEDIDO\";")
            .And.Contain(":a1 := l_payload.\"CLIENTE\";");
    }

    [Theory]
    [InlineData("NUMBER", OracleDbType.Decimal)]
    [InlineData("integer", OracleDbType.Decimal)]
    [InlineData("VARCHAR2", OracleDbType.Varchar2)]
    [InlineData("CHAR", OracleDbType.Varchar2)]
    [InlineData("DATE", OracleDbType.Date)]
    [InlineData("TIMESTAMP(6)", OracleDbType.TimeStamp)]
    [InlineData("TIMESTAMP", OracleDbType.TimeStamp)]
    public void ToDbType_DeveMapearTiposSuportados(string oracleType, OracleDbType expected)
        => PlSqlUdtDequeueStrategy.ToDbType(oracleType).Should().Be(expected);

    [Theory]
    [InlineData("CLOB")]
    [InlineData("TIPO_ANINHADO")]
    public void ToDbType_DeveRetornarNuloParaTiposNaoSuportados(string oracleType)
        => PlSqlUdtDequeueStrategy.ToDbType(oracleType).Should().BeNull();

    [Fact]
    public async Task PlSqlUdt_DeveExigirUdtRegistrado()
    {
        var strategy = new PlSqlUdtDequeueStrategy(new OracleAQListenerOptions(), new UdtMapper(), Microsoft.Extensions.Logging.Abstractions.NullLogger<PlSqlUdtDequeueStrategy>.Instance);

        var act = () => strategy.DequeueAsync(new OracleConnection(), ListenerDiscovery.Describe(typeof(PedidoListener)), CancellationToken.None);

        await act.Should().ThrowAsync<SquareLabs.OracleAQ.Extensions.Domain.Exceptions.OracleAQConfigurationException>().WithMessage("*RegisterQueueUdt*");
    }

    [Fact]
    public async Task NativeUdt_DeveExigirUdtRegistrado()
    {
        var strategy = new NativeUdtDequeueStrategy(new OracleAQListenerOptions(), new UdtMapper(), Microsoft.Extensions.Logging.Abstractions.NullLogger<NativeUdtDequeueStrategy>.Instance);

        var act = () => strategy.DequeueAsync(null!, ListenerDiscovery.Describe(typeof(PedidoListener)), CancellationToken.None);

        await act.Should().ThrowAsync<SquareLabs.OracleAQ.Extensions.Domain.Exceptions.OracleAQConfigurationException>().WithMessage("*RegisterQueueUdt*");
    }
}

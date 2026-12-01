using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Oracle.ManagedDataAccess.Client;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Application.Options;
using SquareLabs.OracleAQ.Extensions.Application.Services;
using SquareLabs.OracleAQ.Extensions.Domain.Enums;
using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;
using SquareLabs.OracleAQ.Extensions.Domain.Models;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Hosting;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging;
using SquareLabs.OracleAQ.Extensions.Tests.Fixtures;

namespace SquareLabs.OracleAQ.Extensions.Tests.Infrastructure;

public class HostingTests
{
    private static OracleAQHostedService BuildHostedService(
        IReadOnlyList<ListenerDescriptor> listeners,
        OracleAQListenerOptions options,
        Mock<IQueueConsumer> consumer,
        Mock<IUdtTypeRegistrar>? registrar = null)
        => new(new ListenerRegistry(listeners), consumer.Object, (registrar ?? new Mock<IUdtTypeRegistrar>()).Object,
            options, NullLogger<OracleAQHostedService>.Instance);

    [Fact]
    public async Task HostedService_SemListeners_NaoDeveIniciarConsumidores()
    {
        var consumer = new Mock<IQueueConsumer>();
        using var service = BuildHostedService([], new OracleAQListenerOptions(), consumer);

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);

        consumer.Verify(c => c.RunAsync(It.IsAny<ListenerDescriptor>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HostedService_DeveIniciarUmConsumidorPorListenerEValidarUdts()
    {
        var consumer = new Mock<IQueueConsumer>();
        consumer.Setup(c => c.RunAsync(It.IsAny<ListenerDescriptor>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var registrar = new Mock<IUdtTypeRegistrar>();
        var options = new OracleAQListenerOptions().RegisterQueueUdt("FILA_PEDIDOS", "T1").RegisterQueueUdt("OWNER.FILA_ITENS", "T2");
        var listeners = ListenerDiscovery.DiscoverTypes([typeof(PedidoListener), typeof(ItemListener)]);
        using var service = BuildHostedService(listeners, options, consumer, registrar);

        await service.StartAsync(CancellationToken.None);
        await service.ExecuteTask!;

        consumer.Verify(c => c.RunAsync(It.IsAny<ListenerDescriptor>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        registrar.Verify(r => r.Register(It.IsAny<IEnumerable<System.Reflection.Assembly>>()), Times.Once);
    }

    [Fact]
    public async Task HostedService_EmOracle10g_NaoDeveRegistrarClassesUdtDoDriver()
    {
        var consumer = new Mock<IQueueConsumer>();
        consumer.Setup(c => c.RunAsync(It.IsAny<ListenerDescriptor>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var registrar = new Mock<IUdtTypeRegistrar>();
        var options = new OracleAQListenerOptions { CompatibilityLevel = OracleCompatibilityLevel.Oracle10g }
            .RegisterQueueUdt("FILA_PEDIDOS", "TIPO_PEDIDO");
        using var service = BuildHostedService(ListenerDiscovery.DiscoverTypes([typeof(PedidoListener)]), options, consumer, registrar);

        await service.StartAsync(CancellationToken.None);
        await service.ExecuteTask!;

        consumer.Verify(c => c.RunAsync(It.IsAny<ListenerDescriptor>(), It.IsAny<CancellationToken>()), Times.Once);
        registrar.Verify(r => r.Register(It.IsAny<IEnumerable<System.Reflection.Assembly>>()), Times.Never);
    }

    [Fact]
    public async Task HostedService_DeveFalharRapidoQuandoFilaNaoTemUdt()
    {
        var consumer = new Mock<IQueueConsumer>();
        using var service = BuildHostedService(ListenerDiscovery.DiscoverTypes([typeof(PedidoListener)]), new OracleAQListenerOptions(), consumer);

        await service.StartAsync(CancellationToken.None);
        var act = () => service.ExecuteTask!;

        await act.Should().ThrowAsync<OracleAQConfigurationException>().WithMessage("*FILA_PEDIDOS*");
        consumer.Verify(c => c.RunAsync(It.IsAny<ListenerDescriptor>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task QueueConsumer_DeveTentarNovamenteAposFalhaDeConexaoEParaNoCancelamento()
    {
        var attempts = 0;
        var connections = new Mock<IOracleConnectionFactory>();
        connections.Setup(c => c.OpenAsync(It.IsAny<CancellationToken>()))
            .Returns<CancellationToken>(_ =>
            {
                Interlocked.Increment(ref attempts);
                return Task.FromException<OracleConnection>(new InvalidOperationException("banco fora"));
            });

        var strategies = new Mock<IDequeueStrategyFactory>();
        strategies.Setup(s => s.Create(It.IsAny<ListenerDescriptor>())).Returns(Mock.Of<IDequeueStrategy>());

        var options = new OracleAQListenerOptions { RetryDelay = TimeSpan.FromMilliseconds(10) };
        var consumer = new QueueConsumer(connections.Object, strategies.Object, Mock.Of<IMessageDispatcher>(), options, NullLogger<QueueConsumer>.Instance);

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(250));
        await consumer.RunAsync(ListenerDiscovery.Describe(typeof(PedidoListener)), cts.Token);

        attempts.Should().BeGreaterThan(1);
    }

    [Fact]
    public async Task QueueConsumer_NaoDeveAbrirConexaoSeJaCancelado()
    {
        var connections = new Mock<IOracleConnectionFactory>();
        var strategies = new Mock<IDequeueStrategyFactory>();
        strategies.Setup(s => s.Create(It.IsAny<ListenerDescriptor>())).Returns(Mock.Of<IDequeueStrategy>());
        var consumer = new QueueConsumer(connections.Object, strategies.Object, Mock.Of<IMessageDispatcher>(), new OracleAQListenerOptions(), NullLogger<QueueConsumer>.Instance);

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await consumer.RunAsync(ListenerDiscovery.Describe(typeof(PedidoListener)), cts.Token);

        connections.Verify(c => c.OpenAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}

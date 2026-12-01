using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Oracle.ManagedDataAccess.Client;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Application.Options;
using SquareLabs.OracleAQ.Extensions.Application.Services;
using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;
using SquareLabs.OracleAQ.Extensions.Domain.Models;
using SquareLabs.OracleAQ.Extensions.Domain.ValueObjects;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Hosting;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Udt;
using SquareLabs.OracleAQ.Extensions.Tests.Fixtures;

namespace SquareLabs.OracleAQ.Extensions.Tests.Infrastructure;

public class HostingTests
{
    private static OracleAQHostedService BuildHostedService(
        IReadOnlyList<ListenerDescriptor> listeners,
        Mock<IQueueConsumer> consumer,
        Mock<IUdtClassValidator>? validator = null)
        => new(new ListenerRegistry(listeners), consumer.Object, (validator ?? new Mock<IUdtClassValidator>()).Object,
            NullLogger<OracleAQHostedService>.Instance);

    [Fact]
    public async Task HostedService_SemListeners_NaoDeveIniciarConsumidores()
    {
        var consumer = new Mock<IQueueConsumer>();
        using var service = BuildHostedService([], consumer);

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);

        consumer.Verify(c => c.RunAsync(It.IsAny<ListenerDescriptor>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HostedService_DeveValidarUdtsEIniciarUmConsumidorPorListener()
    {
        var consumer = new Mock<IQueueConsumer>();
        consumer.Setup(c => c.RunAsync(It.IsAny<ListenerDescriptor>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var validator = new Mock<IUdtClassValidator>();
        using var service = BuildHostedService(ListenerDiscovery.DiscoverTypes([typeof(PedidoListener), typeof(ItemListener)]), consumer, validator);

        await service.StartAsync(CancellationToken.None);
        await service.ExecuteTask!;

        validator.Verify(v => v.Validate(It.IsAny<IEnumerable<ListenerDescriptor>>()), Times.Once);
        consumer.Verify(c => c.RunAsync(It.IsAny<ListenerDescriptor>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task HostedService_DeveFalharSemIniciarConsumidoresQuandoUdtInvalido()
    {
        var consumer = new Mock<IQueueConsumer>();
        var validator = new Mock<IUdtClassValidator>();
        validator.Setup(v => v.Validate(It.IsAny<IEnumerable<ListenerDescriptor>>())).Throws(new OracleAQConfigurationException("sem classe UDT"));
        using var service = BuildHostedService(ListenerDiscovery.DiscoverTypes([typeof(PedidoListener)]), consumer, validator);

        await service.StartAsync(CancellationToken.None);
        var act = () => service.ExecuteTask!;

        await act.Should().ThrowAsync<OracleAQConfigurationException>().WithMessage("*sem classe UDT*");
        consumer.Verify(c => c.RunAsync(It.IsAny<ListenerDescriptor>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void UdtClassValidator_DeveEncontrarAClasseGeradaParaAMensagem()
    {
        var validator = new UdtClassValidator(NullLogger<UdtClassValidator>.Instance);

        var act = () => validator.Validate(ListenerDiscovery.DiscoverTypes([typeof(PedidoListener), typeof(ItemListener)]));

        act.Should().NotThrow();
    }

    [Fact]
    public void UdtClassValidator_DeveFalharQuandoNaoHaClasseParaOTipo()
    {
        var validator = new UdtClassValidator(NullLogger<UdtClassValidator>.Instance);
        var listener = new ListenerDescriptor(typeof(PedidoListener), typeof(PedidoMessage), OracleIdentifier.Parse("FILA"), OracleIdentifier.Parse("OUTRO.TIPO"));

        var act = () => validator.Validate([listener]);

        act.Should().Throw<OracleAQConfigurationException>().WithMessage("*OUTRO.TIPO*analyzer*");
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

        var options = new OracleAQListenerOptions { RetryDelay = TimeSpan.FromMilliseconds(10) };
        var consumer = new QueueConsumer(connections.Object, Mock.Of<IDequeueStrategy>(), Mock.Of<IMessageDispatcher>(), options, NullLogger<QueueConsumer>.Instance);

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(250));
        await consumer.RunAsync(ListenerDiscovery.Describe(typeof(PedidoListener)), cts.Token);

        attempts.Should().BeGreaterThan(1);
    }

    [Fact]
    public async Task QueueConsumer_NaoDeveAbrirConexaoSeJaCancelado()
    {
        var connections = new Mock<IOracleConnectionFactory>();
        var consumer = new QueueConsumer(connections.Object, Mock.Of<IDequeueStrategy>(), Mock.Of<IMessageDispatcher>(), new OracleAQListenerOptions(), NullLogger<QueueConsumer>.Instance);

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await consumer.RunAsync(ListenerDiscovery.Describe(typeof(PedidoListener)), cts.Token);

        connections.Verify(c => c.OpenAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}

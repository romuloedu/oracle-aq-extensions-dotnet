using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SquareLabs.OracleAQ.Extensions.Application.Services;
using SquareLabs.OracleAQ.Extensions.Tests.Fixtures;

namespace SquareLabs.OracleAQ.Extensions.Tests.Infrastructure;

public class MessageDispatcherTests
{
    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddScoped<IContador, Contador>();
        services.AddScoped<ListenerComDependencia>();
        services.AddScoped<ListenerQueFalha>();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    [Fact]
    public async Task DispatchAsync_DeveInvocarOListenerEmUmEscopoPorMensagem()
    {
        ListenerComDependencia.Instances.Clear();
        using var provider = BuildProvider();
        var dispatcher = new MessageDispatcher(provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<MessageDispatcher>.Instance);
        var descriptor = ListenerDiscovery.Describe(typeof(ListenerComDependencia));

        await dispatcher.DispatchAsync(descriptor, new PedidoMessage(), CancellationToken.None);
        await dispatcher.DispatchAsync(descriptor, new PedidoMessage(), CancellationToken.None);

        ListenerComDependencia.Instances.Should().HaveCount(2);
        ListenerComDependencia.Instances[0].Should().NotBeSameAs(ListenerComDependencia.Instances[1]);
        ListenerComDependencia.Instances.Should().OnlyContain(c => c.Valor == 1);
    }

    [Fact]
    public async Task DispatchAsync_DevePropagarExcecoesDoListener()
    {
        using var provider = BuildProvider();
        var dispatcher = new MessageDispatcher(provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<MessageDispatcher>.Instance);

        var act = () => dispatcher.DispatchAsync(ListenerDiscovery.Describe(typeof(ListenerQueFalha)), new PedidoMessage(), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("falha do negócio");
    }
}

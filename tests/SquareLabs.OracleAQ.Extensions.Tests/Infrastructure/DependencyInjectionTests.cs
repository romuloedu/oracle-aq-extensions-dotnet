using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Application.Options;
using SquareLabs.OracleAQ.Extensions.Domain.Enums;
using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;
using SquareLabs.OracleAQ.Extensions.Infrastructure;
using SquareLabs.OracleAQ.Extensions.Tests.Fixtures;

namespace SquareLabs.OracleAQ.Extensions.Tests.Infrastructure;

public class DependencyInjectionTests
{
    private static ServiceCollection NewServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Data Source=localhost:1521/XE;User Id=u;Password=p;",
        }).Build());
        return services;
    }

    [Fact]
    public void AddOracleAQListener_DeveRegistrarServicosEOrquestrador()
    {
        var services = NewServices();

        services.AddOracleAQListener<PedidoListener>(o => o.RegisterQueueUdt("FILA_PEDIDOS", "TIPO_PEDIDO"));
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IUdtMapper>().Should().NotBeNull();
        provider.GetRequiredService<IJsonMessageMapper>().Should().NotBeNull();
        provider.GetRequiredService<IDequeueStrategyFactory>().Should().NotBeNull();
        provider.GetRequiredService<IMessageDispatcher>().Should().NotBeNull();
        provider.GetRequiredService<IQueueConsumer>().Should().NotBeNull();
        provider.GetRequiredService<IOracleConnectionFactory>().Should().NotBeNull();
        provider.GetRequiredService<IListenerRegistry>().Listeners.Should().ContainSingle()
            .Which.ListenerType.Should().Be<PedidoListener>();
        provider.GetServices<IHostedService>().Should().ContainSingle(h => h.GetType().Name == "OracleAQHostedService");

        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<PedidoListener>().Should().NotBeNull();
    }

    [Fact]
    public void AddOracleAQListener_VariasChamadasDevemAcumularListenersSemDuplicarOrquestrador()
    {
        var services = NewServices();

        services.AddOracleAQListener<PedidoListener>(o => o.RegisterQueueUdt("FILA_PEDIDOS", "T1"));
        services.AddOracleAQListener<ItemListener>(o => o.RegisterQueueUdt("OWNER.FILA_ITENS", "T2"));
        services.AddOracleAQListener<PedidoListener>(_ => { });
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IListenerRegistry>().Listeners.Should().HaveCount(2);
        provider.GetServices<IHostedService>().Should().ContainSingle();
        provider.GetRequiredService<OracleAQListenerOptions>().QueueToUdtMap.Should().HaveCount(2);
    }

    [Fact]
    public void AddOracleAQListeners_ComAssemblyValido_NaoDeveRegistrarOrquestradorSemListeners()
    {
        var services = NewServices();

        services.AddOracleAQListeners(_ => { }, typeof(OracleAQListenerOptions).Assembly);
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IListenerRegistry>().Listeners.Should().BeEmpty();
        provider.GetServices<IHostedService>().Should().BeEmpty();
    }

    [Fact]
    public void AddOracleAQListeners_DeveFalharParaAssemblyComListenerInvalido()
    {
        var act = () => NewServices().AddOracleAQListeners(_ => { }, typeof(PedidoListener).Assembly);

        act.Should().Throw<OracleAQConfigurationException>();
    }

    [Fact]
    public void AddOracleAQListener_DeveAplicarCompatibilityLevel()
    {
        var services = NewServices();
        services.AddOracleAQListener<PedidoListener>(o => o.CompatibilityLevel = OracleCompatibilityLevel.Oracle10g);
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<OracleAQListenerOptions>().CompatibilityLevel.Should().Be(OracleCompatibilityLevel.Oracle10g);
    }

    [Fact]
    public void Opcoes_InvalidasDevemFalharAoResolver()
    {
        var services = NewServices();
        services.AddOracleAQListener<PedidoListener>(o => o.DequeueWaitSeconds = 0);
        using var provider = services.BuildServiceProvider();

        var act = () => provider.GetRequiredService<IOptions<OracleAQListenerOptions>>().Value;

        act.Should().Throw<OptionsValidationException>().WithMessage("*DequeueWaitSeconds*");
    }

    [Fact]
    public void AddOracleAQListener_DeveRejeitarArgumentosNulos()
    {
        ((Action)(() => ((IServiceCollection)null!).AddOracleAQListener<PedidoListener>(_ => { }))).Should().Throw<ArgumentNullException>();
        ((Action)(() => NewServices().AddOracleAQListener<PedidoListener>(null!))).Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public async Task ConnectionFactory_DeveFalharQuandoConnectionStringNaoExiste()
    {
        var services = NewServices();
        services.AddOracleAQListener<PedidoListener>(o => o.ConnectionStringName = "Inexistente");
        using var provider = services.BuildServiceProvider();

        var act = () => provider.GetRequiredService<IOracleConnectionFactory>().OpenAsync(CancellationToken.None);

        await act.Should().ThrowAsync<OracleAQConfigurationException>().WithMessage("*Inexistente*");
    }
}

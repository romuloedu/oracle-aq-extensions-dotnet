using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;
using SquareLabs.OracleAQ.Extensions.Infrastructure;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging;
using SquareLabs.OracleAQ.Extensions.Tests.TestHelpers;

namespace SquareLabs.OracleAQ.Extensions.Tests.Integration;

/// <summary>
/// Testes de integração para o <see cref="OracleAQOrchestratorService"/>.
/// </summary>
public class OracleAQOrchestratorServiceIntegrationTests : BaseTestWithServices
{
    /// <summary>
    /// Testa se o orquestrador consegue descobrir listeners registrados.
    /// </summary>
    [Fact]
    public void OrchestratorService_DeveDescobrirListenersRegistrados()
    {
        // Arrange
        Services.AddOracleAQListeners(options =>
        {
            options.ConnectionStringName = "TestConnection";
            options.RegisterQueueUdt("TEST_QUEUE", "TEST_UDT");
        }, typeof(TestIntegrationListener).Assembly);

        var serviceProvider = Services.BuildServiceProvider();

        // Act
        var listeners = serviceProvider.GetServices<IOracleAQListenerMarker>();
        var hostedServices = serviceProvider.GetServices<IHostedService>();

        // Assert
        listeners.Should().NotBeEmpty();
        listeners.Should().Contain(l => l.GetType() == typeof(TestIntegrationListener));
        hostedServices.Should().Contain(h => h.GetType().Name.Contains("OracleAQOrchestratorService"));
    }

    /// <summary>
    /// Testa se o orquestrador funciona sem listeners.
    /// </summary>
    [Fact]
    public void OrchestratorService_DeveFuncionarSemListeners()
    {
        // Arrange
        Services.AddOracleAQListeners(options =>
        {
            options.ConnectionStringName = "TestConnection";
        }, typeof(object).Assembly); // Assembly sem listeners

        var serviceProvider = Services.BuildServiceProvider();

        // Act
        var listeners = serviceProvider.GetServices<IOracleAQListenerMarker>();
        var hostedServices = serviceProvider.GetServices<IHostedService>();

        // Assert
        listeners.Should().BeEmpty();
        // Hosted service não deve ser registrado se não há listeners
        hostedServices.Should().NotContain(h => h.GetType().Name.Contains("OracleAQOrchestratorService"));
    }

    /// <summary>
    /// Testa a configuração completa do serviço.
    /// </summary>
    [Fact]
    public void OrchestratorService_DeveConfigurarServicoCompletamente()
    {
        // Arrange & Act
        Services.AddOracleAQListeners(options =>
        {
            options.ConnectionStringName = "TestConnection";
            options.RegisterQueueUdt("TEST_QUEUE", "TEST_UDT");
            options.RegisterQueueUdt("ANOTHER_QUEUE", "ANOTHER_UDT");
        }, typeof(TestIntegrationListener).Assembly);

        var serviceProvider = Services.BuildServiceProvider();

        // Assert
        // Verificar opções
        var options = serviceProvider.GetService<OracleAQListenerOptions>();
        options.Should().NotBeNull();
        options!.ConnectionStringName.Should().Be("TestConnection");
        options.QueueToUdtMap.Should().ContainKey("TEST_QUEUE");
        options.QueueToUdtMap.Should().ContainKey("ANOTHER_QUEUE");

        // Verificar UdtMapper
        var udtMapper = serviceProvider.GetService<IUdtMapper>();
        udtMapper.Should().NotBeNull();
        udtMapper.Should().BeAssignableTo<IUdtMapper>();

        // Verificar listeners
        var listeners = serviceProvider.GetServices<IOracleAQListenerMarker>();
        listeners.Should().NotBeEmpty();

        // Verificar hosted service
        var hostedServices = serviceProvider.GetServices<IHostedService>();
        hostedServices.Should().Contain(h => h.GetType().Name.Contains("OracleAQOrchestratorService"));
    }

    /// <summary>
    /// Testa se o listener pode ser resolvido como scoped.
    /// </summary>
    [Fact]
    public void ListenerService_DeveSerResolvidoComoScoped()
    {
        // Arrange
        Services.AddOracleAQListeners(options =>
        {
            options.ConnectionStringName = "TestConnection";
        }, typeof(TestIntegrationListener).Assembly);

        var serviceProvider = Services.BuildServiceProvider();

        // Act & Assert
        using (var scope1 = serviceProvider.CreateScope())
        {
            var listener1 = scope1.ServiceProvider.GetService<TestIntegrationListener>();
            listener1.Should().NotBeNull();
        }

        using (var scope2 = serviceProvider.CreateScope())
        {
            var listener2 = scope2.ServiceProvider.GetService<TestIntegrationListener>();
            listener2.Should().NotBeNull();
        }
    }

    /// <summary>
    /// Testa múltiplos listeners com diferentes tipos de mensagem.
    /// </summary>
    [Fact]
    public void OrchestratorService_DeveSuportarMultiplosListeners()
    {
        // Arrange
        Services.AddOracleAQListeners(options =>
        {
            options.ConnectionStringName = "TestConnection";
            options.RegisterQueueUdt("TEST_QUEUE", "TEST_UDT");
            options.RegisterQueueUdt("ANOTHER_QUEUE", "ANOTHER_UDT");
        }, typeof(TestIntegrationListener).Assembly);

        var serviceProvider = Services.BuildServiceProvider();

        // Act
        var listeners = serviceProvider.GetServices<IOracleAQListenerMarker>();

        // Assert
        listeners.Should().HaveCountGreaterOrEqualTo(2);
        listeners.Should().Contain(l => l.GetType() == typeof(TestIntegrationListener));
        listeners.Should().Contain(l => l.GetType() == typeof(AnotherIntegrationListener));
    }

    /// <summary>
    /// Testa injeção de dependências no listener.
    /// </summary>
    [Fact]
    public void ListenerService_DeveReceberDependenciasInjetadas()
    {
        // Arrange
        Services.AddSingleton<IDependencyTestService, DependencyTestService>();
        Services.AddOracleAQListeners(options =>
        {
            options.ConnectionStringName = "TestConnection";
        }, typeof(ListenerWithDependency).Assembly);

        var serviceProvider = Services.BuildServiceProvider();

        // Act
        using var scope = serviceProvider.CreateScope();
        var listener = scope.ServiceProvider.GetService<ListenerWithDependency>();

        // Assert
        listener.Should().NotBeNull();
        listener!.DependencyService.Should().NotBeNull();
        listener.DependencyService.Should().BeOfType<DependencyTestService>();
    }

    protected override void ConfigureServices()
    {
        base.ConfigureServices();

        // Adicionar serviços específicos para testes de integração
        Services.AddSingleton<IDependencyTestService, DependencyTestService>();
    }
}

/// <summary>
/// Listener de teste para integração.
/// </summary>
public class TestIntegrationListener : IOracleAQListener<TestIntegrationMessage>, IOracleAQListenerMarker
{
    public string QueueName => "TEST_QUEUE";

    public Task HandleMessageAsync(TestIntegrationMessage message, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}

/// <summary>
/// Outro listener de teste para integração.
/// </summary>
public class AnotherIntegrationListener : IOracleAQListener<AnotherIntegrationMessage>, IOracleAQListenerMarker
{
    public string QueueName => "ANOTHER_QUEUE";

    public Task HandleMessageAsync(AnotherIntegrationMessage message, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}

/// <summary>
/// Listener com dependência injetada.
/// </summary>
public class ListenerWithDependency : IOracleAQListener<TestIntegrationMessage>, IOracleAQListenerMarker
{
    public string QueueName => "DEPENDENCY_QUEUE";
    public IDependencyTestService DependencyService { get; }

    public ListenerWithDependency(IDependencyTestService dependencyService)
    {
        DependencyService = dependencyService;
    }

    public Task HandleMessageAsync(TestIntegrationMessage message, CancellationToken cancellationToken)
    {
        DependencyService.DoSomething();
        return Task.CompletedTask;
    }
}

/// <summary>
/// Mensagem de teste para integração.
/// </summary>
public class TestIntegrationMessage
{
    public int Id { get; set; }
    public string? Content { get; set; }
}

/// <summary>
/// Outra mensagem de teste para integração.
/// </summary>
public class AnotherIntegrationMessage
{
    public string? Data { get; set; }
}

/// <summary>
/// Interface de serviço de teste para injeção de dependência.
/// </summary>
public interface IDependencyTestService
{
    void DoSomething();
}

/// <summary>
/// Implementação do serviço de teste.
/// </summary>
public class DependencyTestService : IDependencyTestService
{
    public bool WasCalled { get; private set; }

    public void DoSomething()
    {
        WasCalled = true;
    }
}
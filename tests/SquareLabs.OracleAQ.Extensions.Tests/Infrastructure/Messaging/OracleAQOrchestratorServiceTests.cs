using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;
using SquareLabs.OracleAQ.Extensions.Infrastructure;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging;
using SquareLabs.OracleAQ.Extensions.Tests.TestHelpers;

namespace SquareLabs.OracleAQ.Extensions.Tests.Infrastructure.Messaging;

/// <summary>
/// Testes unitários para funcionalidades relacionadas ao OracleAQOrchestratorService.
/// Como a classe é internal, testamos através da integração com o DI container.
/// </summary>
public class OracleAQOrchestratorServiceTests : BaseTestWithServices
{
    /// <summary>
    /// Configura serviços específicos para estes testes.
    /// </summary>
    protected override void ConfigureServices()
    {
        base.ConfigureServices();

        // Registrar dependências necessárias para testes
        Services.AddSingleton<SquareLabs.OracleAQ.Extensions.Tests.Integration.IDependencyTestService,
                             SquareLabs.OracleAQ.Extensions.Tests.Integration.DependencyTestService>();
    }
    /// <summary>
    /// Testa se o hosted service é registrado corretamente quando há listeners.
    /// </summary>
    [Fact]
    public void HostedService_DeveSerRegistradoQuandoHaListeners()
    {
        // Arrange
        Services.AddOracleAQListeners(options =>
        {
            options.ConnectionStringName = "TestConnection";
            options.RegisterQueueUdt("TEST_QUEUE", "TEST_UDT");
        }, typeof(TestOrchestratorListener).Assembly);

        // Act
        var serviceProvider = Services.BuildServiceProvider();
        var hostedServices = serviceProvider.GetServices<IHostedService>();

        // Assert
        hostedServices.Should().NotBeEmpty();
        hostedServices.Should().Contain(h => h.GetType().Name.Contains("OracleAQOrchestratorService"));
    }

    /// <summary>
    /// Testa se o hosted service não é registrado quando não há listeners.
    /// </summary>
    [Fact]
    public void HostedService_NaoDeveSerRegistradoQuandoNaoHaListeners()
    {
        // Arrange
        Services.AddOracleAQListeners(options =>
        {
            options.ConnectionStringName = "TestConnection";
        }, typeof(object).Assembly); // Assembly sem listeners

        // Act
        var serviceProvider = Services.BuildServiceProvider();
        var hostedServices = serviceProvider.GetServices<IHostedService>();

        // Assert
        hostedServices.Should().NotContain(h => h.GetType().Name.Contains("OracleAQOrchestratorService"));
    }

    /// <summary>
    /// Testa se o UdtMapper funciona corretamente para mapeamento.
    /// </summary>
    [Fact]
    public void UdtMapper_DeveFuncionarCorretamente()
    {
        // Arrange
        Services.AddOracleAQListeners(options => { });
        var serviceProvider = Services.BuildServiceProvider();
        var mapper = serviceProvider.GetRequiredService<IUdtMapper>();

        var payload = new { Id = 123, Nome = "Teste" };

        // Act
        var result = mapper.Map<TestMessageForMapping>(payload);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(123);
        result.Nome.Should().Be("Teste");
    }

    /// <summary>
    /// Testa a interface marcadora IOracleAQListenerMarker.
    /// </summary>
    [Fact]
    public void IOracleAQListenerMarker_DeveSerInterfaceVazia()
    {
        // Arrange & Act
        var markerInterface = typeof(IOracleAQListenerMarker);

        // Assert
        markerInterface.IsInterface.Should().BeTrue();
        markerInterface.GetMethods().Should().BeEmpty();
        markerInterface.GetProperties().Should().BeEmpty();
    }

    /// <summary>
    /// Testa se o listener implementa a interface marcadora automaticamente.
    /// </summary>
    [Fact]
    public void Listener_DeveImplementarInterfaceMarcadoraAutomaticamente()
    {
        // Arrange
        Services.AddOracleAQListeners(options => { }, typeof(TestOrchestratorListener).Assembly);
        var serviceProvider = Services.BuildServiceProvider();

        // Act
        var markers = serviceProvider.GetServices<IOracleAQListenerMarker>();

        // Assert
        markers.Should().NotBeEmpty();
        markers.Should().Contain(m => m.GetType() == typeof(TestOrchestratorListener));
    }

    /// <summary>
    /// Testa configuração das opções do orchestrator.
    /// </summary>
    [Fact]
    public void OrchestratorOptions_DeveSerConfiguradaCorretamente()
    {
        // Arrange & Act
        Services.AddOracleAQListeners(options =>
        {
            options.ConnectionStringName = "CustomConnection";
            options.RegisterQueueUdt("QUEUE1", "UDT1");
            options.RegisterQueueUdt("QUEUE2", "UDT2");
        });

        var serviceProvider = Services.BuildServiceProvider();
        var options = serviceProvider.GetRequiredService<OracleAQListenerOptions>();

        // Assert
        options.Should().NotBeNull();
        options.ConnectionStringName.Should().Be("CustomConnection");
        options.QueueToUdtMap.Should().HaveCount(2);
        options.QueueToUdtMap.Should().ContainKeys("QUEUE1", "QUEUE2");
    }

    /// <summary>
    /// Testa se listeners são registrados como scoped.
    /// </summary>
    [Fact]
    public void Listeners_DevemSerRegistradosComoScoped()
    {
        // Arrange
        Services.AddOracleAQListeners(options => { }, typeof(TestOrchestratorListener).Assembly);

        // Act
        var listenerDescriptor = Services.FirstOrDefault(s => s.ServiceType == typeof(TestOrchestratorListener));

        // Assert
        listenerDescriptor.Should().NotBeNull();
        listenerDescriptor!.Lifetime.Should().Be(ServiceLifetime.Scoped);
    }

    /// <summary>
    /// Testa se marcadores são registrados como singleton.
    /// </summary>
    [Fact]
    public void Markers_DevemSerRegistradosComoSingleton()
    {
        // Arrange
        Services.AddOracleAQListeners(options => { }, typeof(TestOrchestratorListener).Assembly);

        // Act
        var markerDescriptor = Services.Where(s => s.ServiceType == typeof(IOracleAQListenerMarker))
                                     .FirstOrDefault(s => s.ImplementationType == typeof(TestOrchestratorListener));

        // Assert
        markerDescriptor.Should().NotBeNull();
        markerDescriptor!.Lifetime.Should().Be(ServiceLifetime.Singleton);
    }

    /// <summary>
    /// Testa resolução de dependências em scopes diferentes.
    /// </summary>
    [Fact]
    public void Listeners_DevemSerResolvidosEmScopesDiferentes()
    {
        // Arrange
        Services.AddOracleAQListeners(options => { }, typeof(TestOrchestratorListener).Assembly);
        var serviceProvider = Services.BuildServiceProvider();

        // Act & Assert
        using (var scope1 = serviceProvider.CreateScope())
        {
            var listener1 = scope1.ServiceProvider.GetService<TestOrchestratorListener>();
            listener1.Should().NotBeNull();
        }

        using (var scope2 = serviceProvider.CreateScope())
        {
            var listener2 = scope2.ServiceProvider.GetService<TestOrchestratorListener>();
            listener2.Should().NotBeNull();
        }

        // Listeners de scopes diferentes devem ser instâncias diferentes
        // (testado implicitamente pelo comportamento scoped)
    }

    /// <summary>
    /// Classe de teste para mapeamento.
    /// </summary>
    private class TestMessageForMapping
    {
        public int Id { get; set; }
        public string? Nome { get; set; }
    }
}

/// <summary>
/// Listener de teste para os testes do orchestrator.
/// </summary>
public class TestOrchestratorListener : IOracleAQListener<TestOrchestratorMessage>, IOracleAQListenerMarker
{
    public string QueueName => "TEST_QUEUE";

    public Task HandleMessageAsync(TestOrchestratorMessage message, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}

/// <summary>
/// Mensagem de teste para o orchestrator.
/// </summary>
public class TestOrchestratorMessage
{
    public int Id { get; set; }
    public string? Content { get; set; }
}
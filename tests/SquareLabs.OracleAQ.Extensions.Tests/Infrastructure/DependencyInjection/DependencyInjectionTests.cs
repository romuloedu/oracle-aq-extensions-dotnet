using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;
using SquareLabs.OracleAQ.Extensions.Infrastructure;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging;
using System.Reflection;

namespace SquareLabs.OracleAQ.Extensions.Tests.Infrastructure.DependencyInjection;

/// <summary>
/// Testes unitários para a classe <see cref="DependencyInjection"/>.
/// </summary>
public class DependencyInjectionTests
{
    /// <summary>
    /// Testa o registro básico de serviços Oracle AQ.
    /// </summary>
    [Fact]
    public void AddOracleAQListeners_DeveRegistrarServicosBasicos()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddOracleAQListeners(options =>
        {
            options.ConnectionStringName = "TestConnection";
        });

        var serviceProvider = services.BuildServiceProvider();

        // Assert
        var options = serviceProvider.GetService<OracleAQListenerOptions>();
        options.Should().NotBeNull();
        options!.ConnectionStringName.Should().Be("TestConnection");

        var udtMapper = serviceProvider.GetService<IUdtMapper>();
        udtMapper.Should().NotBeNull();
        udtMapper.Should().BeAssignableTo<IUdtMapper>();
    }

    /// <summary>
    /// Testa o registro com assembly personalizado.
    /// </summary>
    [Fact]
    public void AddOracleAQListeners_ComAssemblyPersonalizado_DeveRegistrarListenersEncontrados()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging(); // Adicionar logging

        // Registrar dependências necessárias para testes
        services.AddSingleton<SquareLabs.OracleAQ.Extensions.Tests.Integration.IDependencyTestService,
                             SquareLabs.OracleAQ.Extensions.Tests.Integration.DependencyTestService>();

        var assemblyComListeners = Assembly.GetExecutingAssembly();

        // Act
        services.AddOracleAQListeners(options =>
        {
            options.ConnectionStringName = "TestConnection";
        }, assemblyComListeners);

        var serviceProvider = services.BuildServiceProvider();

        // Assert
        var listeners = serviceProvider.GetServices<IOracleAQListenerMarker>();
        listeners.Should().NotBeEmpty();

        // Verificar se o TestListener foi registrado
        var testListenerRegistrado = listeners.Any(l => l.GetType() == typeof(TestListener));
        testListenerRegistrado.Should().BeTrue();
    }

    /// <summary>
    /// Testa se o hosted service é registrado quando há listeners.
    /// </summary>
    [Fact]
    public void AddOracleAQListeners_ComListeners_DeveRegistrarHostedService()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging(); // Adicionar logging

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:TestConnection"] = "Data Source=localhost:1521/TEST;User Id=test;Password=test;"
            })
            .Build();
        services.AddSingleton<IConfiguration>(configuration);

        var assemblyComListeners = Assembly.GetExecutingAssembly();

        // Act
        services.AddOracleAQListeners(options =>
        {
            options.ConnectionStringName = "TestConnection";
        }, assemblyComListeners);

        var serviceProvider = services.BuildServiceProvider();

        // Assert
        var hostedServices = serviceProvider.GetServices<IHostedService>();
        hostedServices.Should().Contain(h => h.GetType().Name.Contains("OracleAQOrchestratorService"));
    }

    /// <summary>
    /// Testa se não é lançada exceção quando assembly é null mas GetEntryAssembly é válido.
    /// </summary>
    [Fact]
    public void AddOracleAQListeners_ComAssemblyNull_DeveTentarUsarEntryAssembly()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act - não deve lançar exceção pois GetEntryAssembly deve retornar um valor válido
        var act = () => services.AddOracleAQListeners(options =>
        {
            options.ConnectionStringName = "TestConnection";
        }, assemblyToScan: null);

        // Assert - deve executar sem exceção
        act.Should().NotThrow();
    }

    /// <summary>
    /// Testa o registro de listeners como scoped.
    /// </summary>
    [Fact]
    public void AddOracleAQListeners_DeveRegistrarListenersComoScoped()
    {
        // Arrange
        var services = new ServiceCollection();
        var assemblyComListeners = Assembly.GetExecutingAssembly();

        // Act
        services.AddOracleAQListeners(options => { }, assemblyComListeners);

        // Assert
        var serviceDescriptor = services.FirstOrDefault(s => s.ServiceType == typeof(TestListener));
        serviceDescriptor.Should().NotBeNull();
        serviceDescriptor!.Lifetime.Should().Be(ServiceLifetime.Scoped);
    }

    /// <summary>
    /// Testa o registro de marcadores como singleton.
    /// </summary>
    [Fact]
    public void AddOracleAQListeners_DeveRegistrarMarcadoresComoSingleton()
    {
        // Arrange
        var services = new ServiceCollection();
        var assemblyComListeners = Assembly.GetExecutingAssembly();

        // Act
        services.AddOracleAQListeners(options => { }, assemblyComListeners);

        // Assert
        var marcadorDescriptor = services.Where(s => s.ServiceType == typeof(IOracleAQListenerMarker))
                                        .FirstOrDefault(s => s.ImplementationType == typeof(TestListener));
        marcadorDescriptor.Should().NotBeNull();
        marcadorDescriptor!.Lifetime.Should().Be(ServiceLifetime.Singleton);
    }

    /// <summary>
    /// Testa se classes abstratas são ignoradas.
    /// </summary>
    [Fact]
    public void AddOracleAQListeners_DeveIgnorarClassesAbstratas()
    {
        // Arrange
        var services = new ServiceCollection();
        var assemblyComListeners = Assembly.GetExecutingAssembly();

        // Act
        services.AddOracleAQListeners(options => { }, assemblyComListeners);

        // Assert
        // Verificar se classes abstratas não estão nos marcadores
        var marcadores = services.Where(s => s.ServiceType == typeof(IOracleAQListenerMarker));
        var hasAbstractListener = marcadores.Any(s => s.ImplementationType != null && s.ImplementationType.IsAbstract);
        hasAbstractListener.Should().BeFalse();
    }

    /// <summary>
    /// Testa se interfaces são ignoradas.
    /// </summary>
    [Fact]
    public void AddOracleAQListeners_DeveIgnorarInterfaces()
    {
        // Arrange
        var services = new ServiceCollection();
        var assemblyComListeners = Assembly.GetExecutingAssembly();

        // Act
        services.AddOracleAQListeners(options => { }, assemblyComListeners);

        // Assert
        // Verificar se interfaces não estão nos marcadores
        var marcadores = services.Where(s => s.ServiceType == typeof(IOracleAQListenerMarker));
        var hasInterfaceListener = marcadores.Any(s => s.ImplementationType != null && s.ImplementationType.IsInterface);
        hasInterfaceListener.Should().BeFalse();
    }

    /// <summary>
    /// Classe de listener de teste.
    /// </summary>
    public class TestListener : IOracleAQListener<TestMessage>, IOracleAQListenerMarker
    {
        public string QueueName => "TEST_QUEUE";

        public Task HandleMessageAsync(TestMessage message, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Classe abstrata de teste (deve ser ignorada).
    /// </summary>
    public abstract class AbstractTestListener : IOracleAQListener<TestMessage>
    {
        public abstract string QueueName { get; }
        public abstract Task HandleMessageAsync(TestMessage message, CancellationToken cancellationToken);
    }

    /// <summary>
    /// Outro listener de teste.
    /// </summary>
    public class AnotherTestListener : IOracleAQListener<AnotherTestMessage>, IOracleAQListenerMarker
    {
        public string QueueName => "ANOTHER_TEST_QUEUE";

        public Task HandleMessageAsync(AnotherTestMessage message, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Classe de mensagem de teste.
    /// </summary>
    public class TestMessage
    {
        public int Id { get; set; }
        public string? Name { get; set; }
    }

    /// <summary>
    /// Outra classe de mensagem de teste.
    /// </summary>
    public class AnotherTestMessage
    {
        public string? Content { get; set; }
    }
}

/// <summary>
/// Testes unitários para a classe <see cref="OracleAQListenerOptions"/>.
/// </summary>
public class OracleAQListenerOptionsTests
{
    /// <summary>
    /// Testa os valores padrão das opções.
    /// </summary>
    [Fact]
    public void Constructor_DeveDefinirValoresPadrao()
    {
        // Arrange & Act
        var options = new OracleAQListenerOptions();

        // Assert
        options.ConnectionStringName.Should().Be("DefaultConnection");
        options.QueueToUdtMap.Should().NotBeNull();
        options.QueueToUdtMap.Should().BeEmpty();
    }

    /// <summary>
    /// Testa o registro de mapeamento queue-UDT.
    /// </summary>
    [Fact]
    public void RegisterQueueUdt_DeveRegistrarMapeamentoCorretamente()
    {
        // Arrange
        var options = new OracleAQListenerOptions();
        const string queueName = "test_queue";
        const string udtTypeName = "test_udt_type";

        // Act
        options.RegisterQueueUdt(queueName, udtTypeName);

        // Assert
        options.QueueToUdtMap.Should().ContainKey(queueName.ToUpperInvariant());
        options.QueueToUdtMap[queueName.ToUpperInvariant()].Should().Be(udtTypeName.ToUpperInvariant());
    }

    /// <summary>
    /// Testa o registro com case insensitive.
    /// </summary>
    [Fact]
    public void RegisterQueueUdt_DeveSerCaseInsensitive()
    {
        // Arrange
        var options = new OracleAQListenerOptions();

        // Act
        options.RegisterQueueUdt("Test_Queue", "Test_UDT_Type");

        // Assert
        options.QueueToUdtMap.Should().ContainKey("TEST_QUEUE");
        options.QueueToUdtMap["TEST_QUEUE"].Should().Be("TEST_UDT_TYPE");
    }

    /// <summary>
    /// Testa a sobrescrita de mapeamento existente.
    /// </summary>
    [Fact]
    public void RegisterQueueUdt_DeveSobrescreverMapeamentoExistente()
    {
        // Arrange
        var options = new OracleAQListenerOptions();
        const string queueName = "test_queue";

        // Act
        options.RegisterQueueUdt(queueName, "primeiro_tipo");
        options.RegisterQueueUdt(queueName, "segundo_tipo");

        // Assert
        options.QueueToUdtMap[queueName.ToUpperInvariant()].Should().Be("SEGUNDO_TIPO");
    }

    /// <summary>
    /// Testa o registro de múltiplos mapeamentos.
    /// </summary>
    [Fact]
    public void RegisterQueueUdt_DevePermitirMultiplosMapeamentos()
    {
        // Arrange
        var options = new OracleAQListenerOptions();

        // Act
        options.RegisterQueueUdt("queue1", "udt1");
        options.RegisterQueueUdt("queue2", "udt2");
        options.RegisterQueueUdt("queue3", "udt3");

        // Assert
        options.QueueToUdtMap.Should().HaveCount(3);
        options.QueueToUdtMap["QUEUE1"].Should().Be("UDT1");
        options.QueueToUdtMap["QUEUE2"].Should().Be("UDT2");
        options.QueueToUdtMap["QUEUE3"].Should().Be("UDT3");
    }
}
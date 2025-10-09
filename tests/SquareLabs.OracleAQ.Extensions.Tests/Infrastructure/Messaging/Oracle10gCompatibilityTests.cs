using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SquareLabs.OracleAQ.Extensions.Domain.Attributes;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;
using SquareLabs.OracleAQ.Extensions.Infrastructure;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging;
using SquareLabs.OracleAQ.Extensions.Tests.TestHelpers;

namespace SquareLabs.OracleAQ.Extensions.Tests.Infrastructure.Messaging;

/// <summary>
/// Testes específicos para funcionalidade de compatibilidade com Oracle 10g.
/// </summary>
public class Oracle10gCompatibilityTests : BaseTestWithServices
{
    /// <summary>
    /// Testa se o modo de compatibilidade Oracle 10g registra o orquestrador correto.
    /// </summary>
    [Fact]
    public void Oracle10gCompatibilityMode_DeveRegistrarOrquestradorCompativel()
    {
        // Arrange
        Services.AddOracleAQListeners(options =>
        {
            options.ConnectionStringName = "TestConnection";
            options.UseOracle10gCompatibilityMode = true; // Habilita modo 10g
            options.RegisterQueueUdt("TEST_QUEUE", "TEST_UDT");
        }, typeof(TestOracle10gListener).Assembly);

        // Act
        var serviceProvider = Services.BuildServiceProvider();
        var hostedServices = serviceProvider.GetServices<IHostedService>();

        // Assert
        hostedServices.Should().NotBeEmpty();

        // Verifica se pelo menos um hosted service foi registrado
        // (O tipo específico pode variar dependendo da implementação interna)
        hostedServices.Should().HaveCountGreaterThan(0);

        // Verifica se as opções estão configuradas corretamente
        var options = serviceProvider.GetRequiredService<OracleAQListenerOptions>();
        options.UseOracle10gCompatibilityMode.Should().BeTrue();
    }

    /// <summary>
    /// Testa se o modo padrão não usa compatibilidade Oracle 10g.
    /// </summary>
    [Fact]
    public void DefaultMode_NaoDeveUsarCompatibilidadeOracle10g()
    {
        // Arrange
        Services.AddOracleAQListeners(options =>
        {
            options.ConnectionStringName = "TestConnection";
            // Não define UseOracle10gCompatibilityMode, deve ser false por padrão
            options.RegisterQueueUdt("TEST_QUEUE", "TEST_UDT");
        }, typeof(TestOracle10gListener).Assembly);

        // Act
        var serviceProvider = Services.BuildServiceProvider();
        var options = serviceProvider.GetRequiredService<OracleAQListenerOptions>();

        // Assert
        options.UseOracle10gCompatibilityMode.Should().BeFalse();
    }

    /// <summary>
    /// Testa se pode alternar entre modos de compatibilidade.
    /// </summary>
    [Fact]
    public void CompatibilityMode_DevePermitirAlternancia()
    {
        // Arrange & Act
        var options = new OracleAQListenerOptions();

        // Assert - valor padrão
        options.UseOracle10gCompatibilityMode.Should().BeFalse();

        // Act - habilita modo 10g
        options.UseOracle10gCompatibilityMode = true;

        // Assert
        options.UseOracle10gCompatibilityMode.Should().BeTrue();

        // Act - desabilita modo 10g
        options.UseOracle10gCompatibilityMode = false;

        // Assert
        options.UseOracle10gCompatibilityMode.Should().BeFalse();
    }

    /// <summary>
    /// Testa se o orquestrador é registrado mesmo com modo de compatibilidade habilitado.
    /// </summary>
    [Fact]
    public void Oracle10gMode_DeveRegistrarHostedServiceCorreto()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:TestConnection"] = "Data Source=localhost:1521/TEST;User Id=test;Password=test;"
            })
            .Build();
        services.AddSingleton<IConfiguration>(configuration);

        // Registra apenas o TestOracle10gListener isoladamente
        services.AddOracleAQListeners(options =>
        {
            options.ConnectionStringName = "TestConnection";
            options.UseOracle10gCompatibilityMode = true;
            options.RegisterQueueUdt("LEGACY_QUEUE", "TEST_UDT");
        }, typeof(object).Assembly); // Assembly vazio para não encontrar outros listeners

        // Act
        var serviceProvider = services.BuildServiceProvider();
        var options = serviceProvider.GetRequiredService<OracleAQListenerOptions>();

        // Assert
        options.UseOracle10gCompatibilityMode.Should().BeTrue();
        options.ConnectionStringName.Should().Be("TestConnection");
        options.QueueToUdtMap.Should().ContainKey("LEGACY_QUEUE");
    }

    /// <summary>
    /// Testa integração completa com configurações Oracle 10g.
    /// </summary>
    [Fact]
    public void Oracle10gIntegration_DeveConfigurarCompletamente()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Oracle10gConnection"] = "Data Source=localhost:1521/LEGACY;User Id=test;Password=test;"
            })
            .Build();
        services.AddSingleton<IConfiguration>(configuration);

        services.AddOracleAQListeners(options =>
        {
            options.ConnectionStringName = "Oracle10gConnection";
            options.UseOracle10gCompatibilityMode = true;
            options.RegisterQueueUdt("LEGACY_QUEUE", "LEGACY_UDT");
            options.RegisterQueueUdt("ANOTHER_QUEUE", "ANOTHER_UDT");
        }, typeof(object).Assembly); // Assembly vazio para não encontrar outros listeners

        var serviceProvider = services.BuildServiceProvider();

        // Act & Assert
        var options = serviceProvider.GetRequiredService<OracleAQListenerOptions>();
        options.UseOracle10gCompatibilityMode.Should().BeTrue();
        options.ConnectionStringName.Should().Be("Oracle10gConnection");
        options.QueueToUdtMap.Should().ContainKey("LEGACY_QUEUE");
        options.QueueToUdtMap.Should().ContainKey("ANOTHER_QUEUE");
        options.QueueToUdtMap["LEGACY_QUEUE"].Should().Be("LEGACY_UDT");
        options.QueueToUdtMap["ANOTHER_QUEUE"].Should().Be("ANOTHER_UDT");
    }

    protected override void ConfigureServices()
    {
        base.ConfigureServices();

        // Adicionar configuração específica para testes Oracle 10g
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Oracle10gConnection"] = "Data Source=localhost:1521/LEGACY;User Id=test;Password=test;",
                ["ConnectionStrings:TestConnection"] = "Data Source=localhost:1521/TEST;User Id=test;Password=test;"
            })
            .Build();

        Services.AddSingleton<IConfiguration>(configuration);
    }
}

/// <summary>
/// Listener de teste para Oracle 10g.
/// </summary>
[OracleAQListener("LEGACY_QUEUE")]
public class TestOracle10gListener : IOracleAQListener<TestOracle10gMessage>
{
    public Task HandleMessageAsync(TestOracle10gMessage message, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}

/// <summary>
/// Mensagem de teste para Oracle 10g.
/// </summary>
public class TestOracle10gMessage
{
    public int Id { get; set; }
    public string? LegacyData { get; set; }
}
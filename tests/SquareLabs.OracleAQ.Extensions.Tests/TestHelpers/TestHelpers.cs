using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging;

namespace SquareLabs.OracleAQ.Extensions.Tests.TestHelpers;

/// <summary>
/// Classe base para testes que necessitam de configuração de serviços.
/// </summary>
public abstract class BaseTestWithServices : IDisposable
{
    protected IServiceProvider ServiceProvider { get; private set; }
    protected IServiceCollection Services { get; private set; }

    protected BaseTestWithServices()
    {
        Services = new ServiceCollection();
        ConfigureServices();
        ServiceProvider = Services.BuildServiceProvider();
    }

    /// <summary>
    /// Configura os serviços básicos para teste.
    /// </summary>
    protected virtual void ConfigureServices()
    {
        // Configuração básica
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Data Source=localhost:1521/XE;User Id=test;Password=test;",
                ["ConnectionStrings:TestConnection"] = "Data Source=localhost:1521/TEST;User Id=test;Password=test;"
            })
            .Build();

        Services.AddSingleton<IConfiguration>(configuration);
        Services.AddLogging(builder => builder.AddConsole());
    }

    public void Dispose()
    {
        if (ServiceProvider is IDisposable disposable)
        {
            disposable.Dispose();
        }
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// Mock para testing de Oracle UDT values.
/// </summary>
public static class OracleMockHelper
{
    /// <summary>
    /// Cria um mock de payload UDT simples.
    /// </summary>
    public static MockUdtPayload CreateMockPayload(int id, string nome, bool ativo = true)
    {
        return new MockUdtPayload
        {
            Id = id,
            Nome = nome,
            Ativo = ativo,
            DataCriacao = DateTime.Now
        };
    }

    /// <summary>
    /// Cria um mock de payload UDT com propriedades Oracle types.
    /// </summary>
    public static MockOracleUdtPayload CreateMockOraclePayload()
    {
        return new MockOracleUdtPayload();
    }
}

/// <summary>
/// Mock de payload UDT para testes.
/// </summary>
public class MockUdtPayload
{
    public int Id { get; set; }
    public string? Nome { get; set; }
    public bool Ativo { get; set; }
    public DateTime DataCriacao { get; set; }
    public decimal? Valor { get; set; }
}

/// <summary>
/// Mock de payload UDT com tipos Oracle para testes.
/// </summary>
public class MockOracleUdtPayload
{
    // Simula propriedades que viriam do Oracle
    public object? OracleString { get; set; }
    public object? OracleDecimal { get; set; }
    public object? OracleTimeStamp { get; set; }
}

/// <summary>
/// Mock de listener para testes.
/// </summary>
public class MockListener : IOracleAQListener<MockMessage>, IOracleAQListenerMarker
{
    public string QueueName { get; set; } = "TEST_QUEUE";
    public List<MockMessage> MessagesProcessed { get; } = new();
    public bool ThrowException { get; set; } = false;
    public TimeSpan ProcessingDelay { get; set; } = TimeSpan.Zero;

    public async Task HandleMessageAsync(MockMessage message, CancellationToken cancellationToken)
    {
        if (ThrowException)
        {
            throw new InvalidOperationException("Mock exception for testing");
        }

        if (ProcessingDelay > TimeSpan.Zero)
        {
            await Task.Delay(ProcessingDelay, cancellationToken);
        }

        MessagesProcessed.Add(message);
    }
}

/// <summary>
/// Mock de mensagem para testes.
/// </summary>
public class MockMessage
{
    public int Id { get; set; }
    public string? Content { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;
}

/// <summary>
/// Factory para criação de objetos de teste.
/// </summary>
public static class TestDataFactory
{
    /// <summary>
    /// Cria uma mensagem de teste padrão.
    /// </summary>
    public static MockMessage CreateMockMessage(int id = 1, string content = "Test content")
    {
        return new MockMessage
        {
            Id = id,
            Content = content,
            Timestamp = DateTime.Now
        };
    }

    /// <summary>
    /// Cria múltiplas mensagens de teste.
    /// </summary>
    public static IEnumerable<MockMessage> CreateMockMessages(int count)
    {
        for (int i = 1; i <= count; i++)
        {
            yield return CreateMockMessage(i, $"Test content {i}");
        }
    }

    /// <summary>
    /// Cria um CancellationToken que cancela após o tempo especificado.
    /// </summary>
    public static CancellationToken CreateTimeoutToken(TimeSpan timeout)
    {
        var cts = new CancellationTokenSource(timeout);
        return cts.Token;
    }
}

/// <summary>
/// Extensões úteis para testes.
/// </summary>
public static class TestExtensions
{
    /// <summary>
    /// Verifica se um serviço foi registrado no container.
    /// </summary>
    public static bool IsServiceRegistered<T>(this IServiceCollection services)
    {
        return services.Any(s => s.ServiceType == typeof(T));
    }

    /// <summary>
    /// Verifica se um serviço foi registrado com um tempo de vida específico.
    /// </summary>
    public static bool IsServiceRegistered<T>(this IServiceCollection services, ServiceLifetime lifetime)
    {
        return services.Any(s => s.ServiceType == typeof(T) && s.Lifetime == lifetime);
    }
}
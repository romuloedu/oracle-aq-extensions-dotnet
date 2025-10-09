using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;

namespace SquareLabs.OracleAQ.Extensions.Tests.Domain.Interfaces;

/// <summary>
/// Testes unitários para a interface <see cref="IOracleAQListener{TMessage}"/>.
/// </summary>
public class IOracleAQListenerTests
{
    /// <summary>
    /// Testa se a interface pode ser implementada corretamente.
    /// </summary>
    [Fact]
    public void Interface_DeveSerImplementadaCorretamente()
    {
        // Arrange & Act
        var listener = new TestListener();

        // Assert
        listener.Should().BeAssignableTo<IOracleAQListener<TestMessage>>();
        listener.QueueName.Should().Be("TEST_QUEUE");
    }

    /// <summary>
    /// Testa se o método HandleMessageAsync é chamado corretamente.
    /// </summary>
    [Fact]
    public async Task HandleMessageAsync_DeveSerChamadoCorretamente()
    {
        // Arrange
        var listener = new TestListener();
        var message = new TestMessage { Id = 1, Name = "Teste" };
        var cancellationToken = CancellationToken.None;

        // Act
        await listener.HandleMessageAsync(message, cancellationToken);

        // Assert
        listener.UltimaMensagemProcessada.Should().Be(message);
        listener.FoiChamado.Should().BeTrue();
    }

    /// <summary>
    /// Testa se o listener funciona com cancellation token.
    /// </summary>
    [Fact]
    public async Task HandleMessageAsync_DeveFuncionarComCancellationToken()
    {
        // Arrange
        var listener = new TestListener();
        var message = new TestMessage { Id = 2, Name = "Teste Cancelado" };
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act & Assert
        var act = async () => await listener.HandleMessageAsync(message, cts.Token);
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    /// <summary>
    /// Testa se múltiplos listeners podem ser implementados para diferentes tipos de mensagem.
    /// </summary>
    [Fact]
    public void MultiplosListeners_DevemSerImplementadosParaDiferentesTipos()
    {
        // Arrange & Act
        var testListener = new TestListener();
        var anotherListener = new AnotherTestListener();

        // Assert
        testListener.Should().BeAssignableTo<IOracleAQListener<TestMessage>>();
        anotherListener.Should().BeAssignableTo<IOracleAQListener<AnotherTestMessage>>();

        testListener.QueueName.Should().Be("TEST_QUEUE");
        anotherListener.QueueName.Should().Be("ANOTHER_TEST_QUEUE");
    }

    /// <summary>
    /// Classe de teste que implementa a interface IOracleAQListener.
    /// </summary>
    private class TestListener : IOracleAQListener<TestMessage>, SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.IOracleAQListenerMarker
    {
        public string QueueName => "TEST_QUEUE";
        public TestMessage? UltimaMensagemProcessada { get; private set; }
        public bool FoiChamado { get; private set; }

        public Task HandleMessageAsync(TestMessage message, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            UltimaMensagemProcessada = message;
            FoiChamado = true;

            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Outra classe de teste que implementa a interface IOracleAQListener para um tipo diferente.
    /// </summary>
    private class AnotherTestListener : IOracleAQListener<AnotherTestMessage>, SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.IOracleAQListenerMarker
    {
        public string QueueName => "ANOTHER_TEST_QUEUE";

        public Task HandleMessageAsync(AnotherTestMessage message, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Classe de mensagem de teste.
    /// </summary>
    private class TestMessage
    {
        public int Id { get; set; }
        public string? Name { get; set; }
    }

    /// <summary>
    /// Outra classe de mensagem de teste.
    /// </summary>
    private class AnotherTestMessage
    {
        public string? Content { get; set; }
    }
}
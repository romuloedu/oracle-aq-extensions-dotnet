using SquareLabs.OracleAQ.Extensions.Domain.Models;

namespace SquareLabs.OracleAQ.Extensions.Application.Interfaces;

/// <summary>
/// Consome continuamente a fila de um listener até o cancelamento, reconectando em caso de falha.
/// </summary>
public interface IQueueConsumer
{
    /// <summary>
    /// Executa o laço de consumo do listener.
    /// </summary>
    /// <param name="listener">O listener a ser alimentado.</param>
    /// <param name="stoppingToken">Token sinalizado no encerramento da aplicação.</param>
    /// <returns>Uma tarefa concluída quando o cancelamento é solicitado.</returns>
    Task RunAsync(ListenerDescriptor listener, CancellationToken stoppingToken);
}

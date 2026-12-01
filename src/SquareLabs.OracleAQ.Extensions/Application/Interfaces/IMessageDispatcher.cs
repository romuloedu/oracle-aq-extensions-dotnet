using SquareLabs.OracleAQ.Extensions.Domain.Models;

namespace SquareLabs.OracleAQ.Extensions.Application.Interfaces;

/// <summary>
/// Entrega uma mensagem ao listener responsável por ela.
/// </summary>
public interface IMessageDispatcher
{
    /// <summary>
    /// Resolve o listener em um novo escopo de injeção de dependência e invoca <c>HandleMessageAsync</c>.
    /// </summary>
    /// <param name="listener">Descritor do listener de destino.</param>
    /// <param name="message">A mensagem, instância de <see cref="ListenerDescriptor.MessageType"/>.</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    /// <returns>Uma tarefa que representa o processamento.</returns>
    Task DispatchAsync(ListenerDescriptor listener, object message, CancellationToken cancellationToken);
}

using Oracle.ManagedDataAccess.Client;
using SquareLabs.OracleAQ.Extensions.Domain.Models;

namespace SquareLabs.OracleAQ.Extensions.Application.Interfaces;

/// <summary>
/// Consome (dequeue) a próxima mensagem da fila de um listener.
/// </summary>
public interface IDequeueStrategy
{
    /// <summary>
    /// Tenta obter a próxima mensagem da fila do listener, já convertida para o tipo de mensagem do listener.
    /// </summary>
    /// <remarks>
    /// O dequeue participa da transação corrente da <paramref name="connection"/>: a mensagem só é removida
    /// definitivamente da fila quando o chamador confirma a transação.
    /// </remarks>
    /// <param name="connection">Conexão aberta, com uma transação em andamento.</param>
    /// <param name="listener">O listener que receberá a mensagem.</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    /// <returns>A mensagem mapeada, ou <see langword="null"/> se a fila estava vazia até o tempo limite.</returns>
    /// <exception cref="Domain.Exceptions.MessageMappingException">A mensagem recebida não pôde ser convertida.</exception>
    Task<object?> DequeueAsync(OracleConnection connection, ListenerDescriptor listener, CancellationToken cancellationToken);
}

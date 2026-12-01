using Oracle.ManagedDataAccess.Client;
using SquareLabs.OracleAQ.Extensions.Domain.Models;

namespace SquareLabs.OracleAQ.Extensions.Application.Interfaces;

/// <summary>
/// Estratégia de consumo (dequeue) de uma fila Oracle AQ. Cada versão do Oracle é atendida por uma estratégia adequada.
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
    Task<object?> DequeueAsync(OracleConnection connection, ListenerDescriptor listener, CancellationToken cancellationToken);
}

/// <summary>
/// Seleciona a <see cref="IDequeueStrategy"/> apropriada para um listener.
/// </summary>
public interface IDequeueStrategyFactory
{
    /// <summary>
    /// Obtém a estratégia que deve consumir a fila do listener, conforme a versão de compatibilidade configurada.
    /// </summary>
    /// <param name="listener">O listener.</param>
    /// <returns>A estratégia de dequeue.</returns>
    IDequeueStrategy Create(ListenerDescriptor listener);
}

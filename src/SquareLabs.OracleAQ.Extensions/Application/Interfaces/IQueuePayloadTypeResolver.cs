using Oracle.ManagedDataAccess.Client;
using SquareLabs.OracleAQ.Extensions.Domain.Models;
using SquareLabs.OracleAQ.Extensions.Domain.ValueObjects;

namespace SquareLabs.OracleAQ.Extensions.Application.Interfaces;

/// <summary>
/// Determina qual tipo UDT (objeto) uma fila transporta.
/// </summary>
public interface IQueuePayloadTypeResolver
{
    /// <summary>
    /// Obtém o tipo do payload da fila do listener. A ordem de precedência é: tipo registrado em
    /// <c>RegisterQueueUdt</c>, <c>UdtType</c> do atributo do listener e, por fim, o catálogo do banco
    /// (<c>ALL_QUEUES</c>/<c>ALL_QUEUE_TABLES</c>). O resultado é guardado em cache por fila.
    /// </summary>
    /// <param name="connection">Conexão aberta, usada apenas quando é preciso consultar o catálogo.</param>
    /// <param name="listener">O listener dono da fila.</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    /// <returns>O tipo UDT do payload.</returns>
    /// <exception cref="Domain.Exceptions.OracleAQConfigurationException">
    /// A fila não foi encontrada, não está visível para o usuário ou não possui payload do tipo objeto.
    /// </exception>
    Task<OracleIdentifier> ResolveAsync(OracleConnection connection, ListenerDescriptor listener, CancellationToken cancellationToken);
}

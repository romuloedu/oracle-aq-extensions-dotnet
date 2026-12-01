using Oracle.ManagedDataAccess.Client;

namespace SquareLabs.OracleAQ.Extensions.Application.Interfaces;

/// <summary>
/// Abre conexões com o banco Oracle usando a connection string configurada.
/// </summary>
public interface IOracleConnectionFactory
{
    /// <summary>
    /// Cria e abre uma nova conexão. O chamador é responsável por descartá-la.
    /// </summary>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    /// <returns>Uma conexão aberta.</returns>
    /// <exception cref="Domain.Exceptions.OracleAQConfigurationException">A connection string não foi encontrada.</exception>
    Task<OracleConnection> OpenAsync(CancellationToken cancellationToken);
}

using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Application.Options;
using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Data;

/// <summary>
/// Abre conexões Oracle a partir da connection string explícita ou da seção <c>ConnectionStrings</c> da configuração.
/// </summary>
/// <param name="configuration">Configuração da aplicação.</param>
/// <param name="options">Opções dos listeners.</param>
internal sealed class OracleConnectionFactory(IConfiguration configuration, OracleAQListenerOptions options)
    : IOracleConnectionFactory
{
    /// <inheritdoc />
    public async Task<OracleConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connectionString = options.ConnectionString;
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = configuration.GetConnectionString(options.ConnectionStringName)
                ?? throw new OracleAQConfigurationException(
                    $"A connection string '{options.ConnectionStringName}' não foi encontrada na configuração.");
        }

        var connection = new OracleConnection(connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }
}

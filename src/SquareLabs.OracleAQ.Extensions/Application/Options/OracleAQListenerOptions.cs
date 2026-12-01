namespace SquareLabs.OracleAQ.Extensions.Application.Options;

/// <summary>
/// Opções de configuração dos listeners Oracle AQ.
/// </summary>
public sealed class OracleAQListenerOptions
{
    /// <summary>
    /// Nome da connection string (seção <c>ConnectionStrings</c> da configuração). Padrão: <c>DefaultConnection</c>.
    /// </summary>
    public string ConnectionStringName { get; set; } = "DefaultConnection";

    /// <summary>
    /// Connection string explícita. Quando informada, tem precedência sobre <see cref="ConnectionStringName"/>.
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    /// Tempo máximo, em segundos, que cada tentativa de dequeue aguarda uma mensagem antes de verificar o
    /// cancelamento da aplicação. Padrão: 5 segundos.
    /// </summary>
    public int DequeueWaitSeconds { get; set; } = 5;

    /// <summary>
    /// Intervalo de espera antes de reconectar/tentar novamente após uma falha. Padrão: 5 segundos.
    /// </summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(5);
}

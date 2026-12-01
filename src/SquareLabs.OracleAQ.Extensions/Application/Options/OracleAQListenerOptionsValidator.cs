using Microsoft.Extensions.Options;

namespace SquareLabs.OracleAQ.Extensions.Application.Options;

/// <summary>
/// Valida a consistência de <see cref="OracleAQListenerOptions"/> na inicialização da aplicação.
/// </summary>
internal sealed class OracleAQListenerOptionsValidator : IValidateOptions<OracleAQListenerOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, OracleAQListenerOptions options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.ConnectionString) && string.IsNullOrWhiteSpace(options.ConnectionStringName))
        {
            failures.Add("Informe ConnectionString ou ConnectionStringName.");
        }

        if (options.DequeueWaitSeconds < 1)
        {
            failures.Add("DequeueWaitSeconds deve ser maior ou igual a 1.");
        }

        if (options.RetryDelay < TimeSpan.Zero)
        {
            failures.Add("RetryDelay não pode ser negativo.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}

using System.Text.RegularExpressions;
using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;

namespace SquareLabs.OracleAQ.Extensions.Domain.ValueObjects;

/// <summary>
/// Objeto de valor que representa um identificador Oracle (fila ou tipo), opcionalmente qualificado por schema.
/// </summary>
/// <remarks>
/// O valor é validado e normalizado para maiúsculas, o que garante consistência nos dicionários de
/// configuração e impede que texto arbitrário seja interpolado em comandos SQL.
/// </remarks>
public readonly partial record struct OracleIdentifier
{
    private const int MaxPartLength = 128;

    /// <summary>Obtém o identificador normalizado (maiúsculas), por exemplo <c>OWNER.FILA</c>.</summary>
    public string Value { get; }

    /// <summary>Obtém o schema, quando informado.</summary>
    public string? Schema { get; }

    /// <summary>Obtém o nome do objeto, sem o schema.</summary>
    public string Name { get; }

    private OracleIdentifier(string value, string? schema, string name)
    {
        Value = value;
        Schema = schema;
        Name = name;
    }

    /// <summary>
    /// Cria um identificador a partir do texto informado.
    /// </summary>
    /// <param name="value">Texto no formato <c>NOME</c> ou <c>SCHEMA.NOME</c>.</param>
    /// <returns>O identificador validado e normalizado.</returns>
    /// <exception cref="OracleAQConfigurationException">O texto é vazio ou não é um identificador Oracle válido.</exception>
    public static OracleIdentifier Parse(string? value)
    {
        if (!TryParse(value, out var identifier))
        {
            throw new OracleAQConfigurationException(
                $"'{value}' não é um identificador Oracle válido. Use o formato NOME ou SCHEMA.NOME (letras, números, '_', '$' e '#').");
        }

        return identifier;
    }

    /// <summary>
    /// Tenta criar um identificador a partir do texto informado.
    /// </summary>
    /// <param name="value">Texto no formato <c>NOME</c> ou <c>SCHEMA.NOME</c>.</param>
    /// <param name="identifier">O identificador criado, quando a conversão tem sucesso.</param>
    /// <returns><see langword="true"/> se o texto é um identificador válido.</returns>
    public static bool TryParse(string? value, out OracleIdentifier identifier)
    {
        identifier = default;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var normalized = value.Trim().ToUpperInvariant();
        if (!IdentifierPattern().IsMatch(normalized))
        {
            return false;
        }

        var parts = normalized.Split('.');
        if (parts.Any(p => p.Length > MaxPartLength))
        {
            return false;
        }

        identifier = parts.Length == 2
            ? new OracleIdentifier(normalized, parts[0], parts[1])
            : new OracleIdentifier(normalized, null, parts[0]);
        return true;
    }

    /// <inheritdoc />
    public override string ToString() => Value ?? string.Empty;

    [GeneratedRegex(@"^[A-Z][A-Z0-9_$#]*(\.[A-Z][A-Z0-9_$#]*)?$", RegexOptions.CultureInvariant)]
    private static partial Regex IdentifierPattern();
}

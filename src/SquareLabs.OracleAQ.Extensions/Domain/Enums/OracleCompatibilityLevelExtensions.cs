namespace SquareLabs.OracleAQ.Extensions.Domain.Enums;

/// <summary>
/// Regras de negócio derivadas de <see cref="OracleCompatibilityLevel"/>.
/// </summary>
public static class OracleCompatibilityLevelExtensions
{
    /// <summary>
    /// Indica se a versão exige o consumo de filas <c>RAW</c> com payload JSON em vez de UDT nativo.
    /// </summary>
    /// <param name="level">A versão de compatibilidade.</param>
    /// <returns><see langword="true"/> para Oracle 10g; caso contrário, <see langword="false"/>.</returns>
    public static bool RequiresRawJsonPayload(this OracleCompatibilityLevel level)
        => level <= OracleCompatibilityLevel.Oracle10g;
}

namespace SquareLabs.OracleAQ.Extensions.Domain.Enums;

/// <summary>
/// Regras de negócio derivadas de <see cref="OracleCompatibilityLevel"/>.
/// </summary>
public static class OracleCompatibilityLevelExtensions
{
    /// <summary>
    /// Indica se a versão exige o dequeue via PL/SQL em vez do <c>OracleAQQueue</c> nativo do driver.
    /// </summary>
    /// <param name="level">A versão de compatibilidade.</param>
    /// <returns><see langword="true"/> para Oracle 10g; caso contrário, <see langword="false"/>.</returns>
    public static bool RequiresPlSqlDequeue(this OracleCompatibilityLevel level)
        => level <= OracleCompatibilityLevel.Oracle10g;
}

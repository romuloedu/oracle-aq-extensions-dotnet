namespace SquareLabs.OracleAQ.Extensions.Domain.Enums;

/// <summary>
/// Versão do banco Oracle com a qual a biblioteca deve ser compatível. Define a estratégia de consumo (dequeue) utilizada.
/// </summary>
public enum OracleCompatibilityLevel
{
    /// <summary>
    /// Oracle 10g. O driver não consegue resolver UDTs neste banco; a biblioteca consome filas com payload
    /// <c>RAW</c> contendo JSON via PL/SQL (<c>DBMS_AQ</c>).
    /// </summary>
    Oracle10g = 10,

    /// <summary>Oracle 11g (11.1 e 11.2). Consumo nativo de filas com payload UDT.</summary>
    Oracle11g = 11,

    /// <summary>Oracle 12c (12.1 e 12.2). Consumo nativo de filas com payload UDT.</summary>
    Oracle12c = 12,

    /// <summary>Oracle 18c. Consumo nativo de filas com payload UDT.</summary>
    Oracle18c = 18,

    /// <summary>Oracle 19c. Consumo nativo de filas com payload UDT. É o valor padrão.</summary>
    Oracle19c = 19,
}

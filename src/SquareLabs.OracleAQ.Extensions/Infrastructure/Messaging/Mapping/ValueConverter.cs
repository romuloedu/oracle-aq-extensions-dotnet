using System.Globalization;
using Oracle.ManagedDataAccess.Types;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Mapping;

/// <summary>
/// Converte valores vindos do Oracle (tipos <c>Oracle*</c> ou primitivos .NET)
/// para o tipo da propriedade de destino.
/// </summary>
internal static class ValueConverter
{
    private static readonly string[] TrueTokens = ["true", "1", "s", "y", "sim", "yes", "t"];
    private static readonly string[] FalseTokens = ["false", "0", "n", "no", "nao", "não", "f"];

    /// <summary>
    /// Converte <paramref name="value"/> para <paramref name="targetType"/>.
    /// </summary>
    /// <param name="value">Valor de origem; <see langword="null"/> e <see cref="DBNull"/> resultam em nulo/default.</param>
    /// <param name="targetType">Tipo da propriedade de destino.</param>
    /// <returns>O valor convertido.</returns>
    /// <exception cref="InvalidCastException">O valor não é conversível para o tipo de destino.</exception>
    public static object? Convert(object? value, Type targetType)
    {
        value = Unwrap(value);

        var underlying = Nullable.GetUnderlyingType(targetType) ?? targetType;

        if (value is null)
        {
            return targetType.IsValueType && Nullable.GetUnderlyingType(targetType) is null
                ? Activator.CreateInstance(targetType)
                : null;
        }

        if (underlying.IsInstanceOfType(value))
        {
            return value;
        }

        if (underlying.IsEnum)
        {
            return value is string name
                ? Enum.Parse(underlying, name, ignoreCase: true)
                : Enum.ToObject(underlying, System.Convert.ChangeType(value, Enum.GetUnderlyingType(underlying), CultureInfo.InvariantCulture));
        }

        if (underlying == typeof(bool))
        {
            return ToBoolean(value);
        }

        if (underlying == typeof(Guid))
        {
            return value is Guid g ? g : Guid.Parse(System.Convert.ToString(value, CultureInfo.InvariantCulture)!);
        }

        if (underlying == typeof(DateTime) && value is string dateText)
        {
            return DateTime.Parse(dateText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        }

        if (underlying == typeof(DateTimeOffset) && value is string offsetText)
        {
            return DateTimeOffset.Parse(offsetText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        }

        if (underlying == typeof(string))
        {
            return System.Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        return System.Convert.ChangeType(value, underlying, CultureInfo.InvariantCulture);
    }

    private static object? Unwrap(object? value) => value switch
    {
        null or DBNull => null,
        OracleDecimal d => d.IsNull ? null : d.Value,
        OracleString s => s.IsNull ? null : s.Value,
        OracleDate d => d.IsNull ? null : d.Value,
        OracleTimeStamp t => t.IsNull ? null : t.Value,
        OracleTimeStampTZ t => t.IsNull ? null : t.Value,
        OracleTimeStampLTZ t => t.IsNull ? null : t.Value,
        OracleBinary b => b.IsNull ? null : b.Value,
        _ => value,
    };

    private static bool ToBoolean(object value)
    {
        if (value is string text)
        {
            var token = text.Trim().ToLowerInvariant();
            if (TrueTokens.Contains(token))
            {
                return true;
            }

            if (FalseTokens.Contains(token))
            {
                return false;
            }

            throw new InvalidCastException($"'{text}' não é um valor booleano reconhecido.");
        }

        return System.Convert.ToDecimal(value, CultureInfo.InvariantCulture) != 0m;
    }
}

using System.Reflection;
using Oracle.ManagedDataAccess.Types;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Mapping;

/// <summary>
/// Mapeia classes UDT do driver Oracle (<c>IOracleCustomType</c>) para mensagens POCO por reflexão.
/// </summary>
/// <remarks>
/// Cada propriedade da mensagem é preenchida pela propriedade da classe UDT cujo nome coincide (ignorando
/// maiúsculas/minúsculas e <c>_</c>) ou cujo <see cref="OracleObjectMappingAttribute"/> coincide com
/// <see cref="Domain.Attributes.OracleUdtPropertyAttribute"/> da mensagem. Os valores são convertidos
/// automaticamente (por exemplo, <see cref="decimal"/> para <see cref="int"/>).
/// </remarks>
internal sealed class UdtMapper : IUdtMapper
{
    /// <inheritdoc />
    public T Map<T>(object udtPayload) where T : class, new()
        => (T)Map(udtPayload, typeof(T));

    /// <inheritdoc />
    public object Map(object udtPayload, Type targetType)
    {
        ArgumentNullException.ThrowIfNull(udtPayload);
        ArgumentNullException.ThrowIfNull(targetType);

        var result = Activator.CreateInstance(targetType)
            ?? throw new MessageMappingException($"Não foi possível instanciar '{targetType.FullName}'.");

        var source = IndexSourceProperties(udtPayload.GetType());

        foreach (var target in MessagePropertyMap.For(targetType).Properties)
        {
            var sourceProperty = target.Keys
                .Select(key => source.GetValueOrDefault(key))
                .FirstOrDefault(p => p is not null);

            if (sourceProperty is null)
            {
                continue;
            }

            try
            {
                var converted = ValueConverter.Convert(sourceProperty.GetValue(udtPayload), target.Property.PropertyType);
                target.Property.SetValue(result, converted);
            }
            catch (Exception ex) when (ex is InvalidCastException or FormatException or OverflowException or ArgumentException)
            {
                throw new MessageMappingException(
                    $"Não foi possível converter a propriedade '{sourceProperty.Name}' do UDT para '{targetType.Name}.{target.Property.Name}'.", ex);
            }
        }

        return result;
    }

    /// <summary>
    /// Indexa as propriedades legíveis do UDT por nome normalizado e pelo nome informado em <c>[OracleObjectMapping]</c>.
    /// </summary>
    private static Dictionary<string, PropertyInfo> IndexSourceProperties(Type sourceType)
    {
        var index = new Dictionary<string, PropertyInfo>();

        foreach (var property in sourceType.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanRead))
        {
            index.TryAdd(MessagePropertyMap.Normalize(property.Name), property);

            var mapping = property.GetCustomAttribute<OracleObjectMappingAttribute>();
            if (mapping?.AttributeName is { Length: > 0 } fieldName)
            {
                index.TryAdd(MessagePropertyMap.Normalize(fieldName), property);
            }
        }

        return index;
    }
}

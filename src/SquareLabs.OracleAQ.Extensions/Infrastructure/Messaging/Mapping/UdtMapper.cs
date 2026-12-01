using System.Reflection;
using Oracle.ManagedDataAccess.Types;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Mapping;

/// <summary>
/// Mapeia o payload de uma fila UDT (classe <c>IOracleCustomType</c> do driver ou dicionário de atributos
/// produzido pelo dequeue via PL/SQL) para mensagens POCO por reflexão.
/// </summary>
/// <remarks>
/// Cada propriedade da mensagem é preenchida pelo campo de origem cujo nome coincide (ignorando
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

        var source = udtPayload is IReadOnlyDictionary<string, object?> attributes
            ? IndexAttributes(attributes)
            : IndexProperties(udtPayload);

        foreach (var target in MessagePropertyMap.For(targetType).Properties)
        {
            var field = target.Keys
                .Select(key => source.GetValueOrDefault(key))
                .FirstOrDefault(f => f is not null);

            if (field is null)
            {
                continue;
            }

            try
            {
                target.Property.SetValue(result, ValueConverter.Convert(field.Value, target.Property.PropertyType));
            }
            catch (Exception ex) when (ex is InvalidCastException or FormatException or OverflowException or ArgumentException)
            {
                throw new MessageMappingException(
                    $"Não foi possível converter o campo '{field.Name}' do UDT para '{targetType.Name}.{target.Property.Name}'.", ex);
            }
        }

        return result;
    }

    /// <summary>Indexa os atributos (nome Oracle → valor) por nome normalizado.</summary>
    private static Dictionary<string, SourceField> IndexAttributes(IReadOnlyDictionary<string, object?> attributes)
    {
        var index = new Dictionary<string, SourceField>();
        foreach (var (name, value) in attributes)
        {
            index.TryAdd(MessagePropertyMap.Normalize(name), new SourceField(name, value));
        }

        return index;
    }

    /// <summary>
    /// Indexa as propriedades legíveis do UDT por nome normalizado e pelo nome informado em <c>[OracleObjectMapping]</c>.
    /// </summary>
    private static Dictionary<string, SourceField> IndexProperties(object payload)
    {
        var index = new Dictionary<string, SourceField>();

        foreach (var property in payload.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanRead))
        {
            var field = new SourceField(property.Name, property.GetValue(payload));
            index.TryAdd(MessagePropertyMap.Normalize(property.Name), field);

            var mapping = property.GetCustomAttribute<OracleObjectMappingAttribute>();
            if (mapping?.AttributeName is { Length: > 0 } fieldName)
            {
                index.TryAdd(MessagePropertyMap.Normalize(fieldName), field);
            }
        }

        return index;
    }

    private sealed record SourceField(string Name, object? Value);
}

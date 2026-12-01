using System.Collections.Concurrent;
using System.Reflection;
using SquareLabs.OracleAQ.Extensions.Domain.Attributes;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Mapping;

/// <summary>
/// Cache das propriedades graváveis de um tipo de mensagem e dos nomes Oracle pelos quais podem ser encontradas.
/// </summary>
internal sealed class MessagePropertyMap
{
    private static readonly ConcurrentDictionary<Type, MessagePropertyMap> Cache = new();

    private MessagePropertyMap(Type type)
    {
        Properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanWrite && p.GetIndexParameters().Length == 0)
            .Select(p => new MappedProperty(p, ResolveKeys(p)))
            .ToArray();
    }

    /// <summary>Obtém as propriedades de destino.</summary>
    public IReadOnlyList<MappedProperty> Properties { get; }

    /// <summary>
    /// Obtém (e armazena em cache) o mapa do tipo informado.
    /// </summary>
    /// <param name="type">Tipo da mensagem.</param>
    /// <returns>O mapa de propriedades.</returns>
    public static MessagePropertyMap For(Type type) => Cache.GetOrAdd(type, static t => new MessagePropertyMap(t));

    /// <summary>
    /// Normaliza um nome para comparação: remove <c>_</c>/<c>-</c> e ignora maiúsculas.
    /// </summary>
    /// <param name="name">O nome original.</param>
    /// <returns>O nome normalizado.</returns>
    public static string Normalize(string name)
        => new(name.Where(static c => c is not ('_' or '-')).Select(char.ToUpperInvariant).ToArray());

    private static string[] ResolveKeys(PropertyInfo property)
    {
        var keys = new List<string>(2);

        var attribute = property.GetCustomAttribute<OracleUdtPropertyAttribute>();
        if (attribute is not null)
        {
            keys.Add(Normalize(attribute.FieldName));
        }

        keys.Add(Normalize(property.Name));
        return [.. keys.Distinct()];
    }

    /// <summary>
    /// Propriedade de destino e as chaves normalizadas, em ordem de prioridade, que a alimentam.
    /// </summary>
    /// <param name="Property">A propriedade.</param>
    /// <param name="Keys">Nomes normalizados aceitos.</param>
    internal sealed record MappedProperty(PropertyInfo Property, string[] Keys);
}

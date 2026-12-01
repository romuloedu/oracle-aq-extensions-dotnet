using System.Text.Json;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Mapping;

/// <summary>
/// Desserializa o JSON publicado em filas <c>RAW</c> usando o mesmo critério de nomes do <see cref="UdtMapper"/>.
/// </summary>
/// <remarks>
/// Chaves como <c>cdPedido</c>, <c>CD_PEDIDO</c> e <c>CdPedido</c> são equivalentes. Valores textuais são convertidos
/// quando o destino é numérico, data ou booleano.
/// </remarks>
internal sealed class JsonMessageMapper : IJsonMessageMapper
{
    private static readonly JsonSerializerOptions NestedOptions = new(JsonSerializerDefaults.Web);

    /// <inheritdoc />
    public object Map(string json, Type targetType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        ArgumentNullException.ThrowIfNull(targetType);

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new MessageMappingException("O payload JSON precisa ser um objeto.");
            }

            return MapObject(document.RootElement, targetType);
        }
        catch (JsonException ex)
        {
            throw new MessageMappingException($"O payload não é um JSON válido para '{targetType.Name}'.", ex);
        }
    }

    private static object MapObject(JsonElement root, Type targetType)
    {
        var result = Activator.CreateInstance(targetType)
            ?? throw new MessageMappingException($"Não foi possível instanciar '{targetType.FullName}'.");

        var values = new Dictionary<string, JsonElement>();
        foreach (var member in root.EnumerateObject())
        {
            values.TryAdd(MessagePropertyMap.Normalize(member.Name), member.Value);
        }

        var mapped = 0;
        foreach (var target in MessagePropertyMap.For(targetType).Properties)
        {
            var key = target.Keys.FirstOrDefault(values.ContainsKey);
            if (key is null)
            {
                continue;
            }

            try
            {
                target.Property.SetValue(result, ConvertElement(values[key], target.Property.PropertyType));
                mapped++;
            }
            catch (Exception ex) when (ex is InvalidCastException or FormatException or OverflowException or ArgumentException or JsonException)
            {
                throw new MessageMappingException(
                    $"Não foi possível converter o campo '{key}' do JSON para '{targetType.Name}.{target.Property.Name}'.", ex);
            }
        }

        if (mapped == 0)
        {
            throw new MessageMappingException(
                $"Nenhum campo do JSON corresponde às propriedades de '{targetType.Name}'. Verifique os nomes ou use [OracleUdtProperty].");
        }

        return result;
    }

    private static object? ConvertElement(JsonElement element, Type propertyType)
    {
        var simple = ValueConverter.FromJson(element);
        return simple is JsonElement complex
            ? complex.Deserialize(propertyType, NestedOptions)
            : ValueConverter.Convert(simple, propertyType);
    }
}

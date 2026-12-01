namespace SquareLabs.OracleAQ.Extensions.Application.Interfaces;

/// <summary>
/// Converte o payload recebido do Oracle em uma mensagem POCO.
/// </summary>
public interface IUdtMapper
{
    /// <summary>
    /// Mapeia o payload UDT para uma nova instância de <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">Tipo da mensagem de destino (construtor público sem parâmetros).</typeparam>
    /// <param name="udtPayload">
    /// Instância da classe UDT (<c>IOracleCustomType</c>) entregue pelo driver, ou um
    /// <see cref="IReadOnlyDictionary{TKey, TValue}"/> (atributo → valor) quando o dequeue é feito via PL/SQL.
    /// </param>
    /// <returns>A mensagem preenchida.</returns>
    /// <exception cref="Domain.Exceptions.MessageMappingException">Um valor não pôde ser convertido.</exception>
    T Map<T>(object udtPayload) where T : class, new();

    /// <summary>
    /// Mapeia o payload UDT para uma nova instância de <paramref name="targetType"/>.
    /// </summary>
    /// <param name="udtPayload">Instância da classe UDT entregue pelo driver.</param>
    /// <param name="targetType">Tipo da mensagem de destino (construtor público sem parâmetros).</param>
    /// <returns>A mensagem preenchida.</returns>
    /// <exception cref="Domain.Exceptions.MessageMappingException">Um valor não pôde ser convertido.</exception>
    object Map(object udtPayload, Type targetType);
}

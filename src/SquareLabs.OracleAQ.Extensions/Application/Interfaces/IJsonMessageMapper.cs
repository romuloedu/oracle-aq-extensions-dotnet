namespace SquareLabs.OracleAQ.Extensions.Application.Interfaces;

/// <summary>
/// Converte um payload JSON (texto) em uma mensagem POCO.
/// </summary>
public interface IJsonMessageMapper
{
    /// <summary>
    /// Desserializa o JSON em uma nova instância de <paramref name="targetType"/>.
    /// </summary>
    /// <remarks>
    /// A correspondência entre chaves e propriedades ignora maiúsculas/minúsculas e separadores
    /// <c>_</c> e respeita <see cref="Domain.Attributes.OracleUdtPropertyAttribute"/>.
    /// </remarks>
    /// <param name="json">Documento JSON cujo elemento raiz é um objeto.</param>
    /// <param name="targetType">Tipo da mensagem de destino (construtor público sem parâmetros).</param>
    /// <returns>A mensagem preenchida.</returns>
    /// <exception cref="Domain.Exceptions.MessageMappingException">O JSON é inválido ou nenhum campo pôde ser mapeado.</exception>
    object Map(string json, Type targetType);
}

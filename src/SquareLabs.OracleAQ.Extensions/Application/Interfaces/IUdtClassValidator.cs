using SquareLabs.OracleAQ.Extensions.Domain.Models;

namespace SquareLabs.OracleAQ.Extensions.Application.Interfaces;

/// <summary>
/// Garante que existe a classe do driver ODP.NET (gerada pelo source generator) para cada tipo UDT usado pelos listeners.
/// </summary>
public interface IUdtClassValidator
{
    /// <summary>
    /// Procura, no assembly de cada mensagem, a classe mapeada para o tipo UDT do listener e a instancia
    /// para antecipar erros de construtor.
    /// </summary>
    /// <param name="listeners">Os listeners a validar.</param>
    /// <exception cref="Domain.Exceptions.OracleAQConfigurationException">
    /// Não existe classe gerada para o tipo, tipicamente porque o source generator não está ativo no projeto da mensagem.
    /// </exception>
    void Validate(IEnumerable<ListenerDescriptor> listeners);
}

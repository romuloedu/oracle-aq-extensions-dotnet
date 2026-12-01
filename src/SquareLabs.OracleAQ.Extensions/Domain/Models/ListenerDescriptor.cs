using SquareLabs.OracleAQ.Extensions.Domain.ValueObjects;

namespace SquareLabs.OracleAQ.Extensions.Domain.Models;

/// <summary>
/// Descreve um listener descoberto: quem processa, qual fila consome e qual tipo de mensagem espera.
/// </summary>
/// <param name="ListenerType">Tipo concreto que implementa <c>IOracleAQListener&lt;TMessage&gt;</c>.</param>
/// <param name="MessageType">Tipo <c>TMessage</c> entregue ao listener.</param>
/// <param name="Queue">Fila Oracle AQ consumida pelo listener.</param>
public sealed record ListenerDescriptor(Type ListenerType, Type MessageType, OracleIdentifier Queue)
{
    /// <summary>Obtém um nome curto e legível para uso em logs.</summary>
    public string DisplayName => $"{ListenerType.Name} ({Queue})";
}

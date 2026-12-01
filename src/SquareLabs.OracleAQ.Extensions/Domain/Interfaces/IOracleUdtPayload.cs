namespace SquareLabs.OracleAQ.Extensions.Domain.Interfaces;

/// <summary>
/// Implementada pelas classes UDT geradas para uma mensagem <c>[OracleUdt]</c>: converte o objeto recebido do
/// Oracle na mensagem entregue ao listener.
/// </summary>
public interface IOracleUdtPayload
{
    /// <summary>
    /// Cria a mensagem a partir dos atributos do objeto Oracle.
    /// </summary>
    /// <returns>Uma nova instância da classe de mensagem.</returns>
    object ToMessage();
}

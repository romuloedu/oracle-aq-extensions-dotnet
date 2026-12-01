namespace SquareLabs.OracleAQ.Extensions.Domain.Interfaces;

/// <summary>
/// Contrato de um consumidor de mensagens de uma fila Oracle AQ.
/// </summary>
/// <remarks>
/// <para>
/// A classe que implementa esta interface deve ser decorada com
/// <see cref="Attributes.OracleAQListenerAttribute"/>. Cada mensagem é processada em um escopo de
/// injeção de dependência próprio, portanto o listener pode receber serviços <c>Scoped</c> (como um <c>DbContext</c>).
/// </para>
/// <para>
/// A mensagem é consumida dentro de uma transação: se <see cref="HandleMessageAsync"/> concluir com sucesso a
/// transação é confirmada; se lançar uma exceção, a mensagem retorna para a fila.
/// </para>
/// </remarks>
/// <typeparam name="TMessage">Tipo da mensagem entregue ao listener (deve ter construtor público sem parâmetros).</typeparam>
public interface IOracleAQListener<in TMessage>
    where TMessage : class
{
    /// <summary>
    /// Processa uma mensagem recebida da fila.
    /// </summary>
    /// <param name="message">A mensagem já mapeada para <typeparamref name="TMessage"/>.</param>
    /// <param name="cancellationToken">Token sinalizado quando a aplicação está sendo encerrada.</param>
    /// <returns>Uma tarefa que representa o processamento assíncrono.</returns>
    Task HandleMessageAsync(TMessage message, CancellationToken cancellationToken);
}

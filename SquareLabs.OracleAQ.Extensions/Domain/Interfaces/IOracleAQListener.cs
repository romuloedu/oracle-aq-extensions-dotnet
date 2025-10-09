namespace SquareLabs.OracleAQ.Extensions.Domain.Interfaces
{
    /// <summary>
    /// Interface para um listener Oracle AQ que processa mensagens do tipo TMessage.
    /// Esta interface define o contrato para um listener que se inscreve em uma fila Oracle AQ
    /// </summary>
    /// <typeparam name="TMessage">O tipo de mensagem que este listener processa.</typeparam>
    public interface IOracleAQListener<in TMessage>
        where TMessage : class
    {
        /// <summary>
        /// Obtém o nome da fila à qual este listener está inscrito.
        /// Esta propriedade é usada para identificar a fila da qual as mensagens serão recebidas.
        /// </summary>
        string QueueName { get; }

        /// <summary>
        /// Manipula a mensagem recebida da fila Oracle AQ.
        /// Este método é chamado quando uma nova mensagem está disponível na fila.
        /// </summary>
        /// <param name="message">A mensagem recebida da fila.</param>
        /// <param name="cancellationToken">O token de cancelamento.</param>
        /// <returns>Uma tarefa que representa a operação assíncrona.</returns>
        Task HandleMessageAsync(TMessage message, CancellationToken cancellationToken);
    }
}
namespace SquareLabs.OracleAQ.Extensions.Domain.Interfaces
{
    /// <summary>
    /// Interface for an Oracle AQ listener that processes messages of type TMessage.
    /// This interface defines the contract for a listener that subscribes to an Oracle AQ queue
    /// </summary>
    /// <typeparam name="TMessage">The type of message that this listener processes.</typeparam>
    public interface IOracleAQListener<in TMessage>
        where TMessage : class
    {
        /// <summary>
        /// Gets the name of the queue that this listener is subscribed to.
        /// This property is used to identify the queue from which messages will be received.
        /// </summary>
        string QueueName { get; }

        /// <summary>
        /// Handles the message received from the Oracle AQ queue.
        /// This method is called when a new message is available in the queue.
        /// </summary>
        /// <param name="message">The message received from the queue.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task HandleMessageAsync(TMessage message, CancellationToken cancellationToken);
    }
}
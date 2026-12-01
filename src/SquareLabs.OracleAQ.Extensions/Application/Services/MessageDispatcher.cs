using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;
using SquareLabs.OracleAQ.Extensions.Domain.Models;

namespace SquareLabs.OracleAQ.Extensions.Application.Services;

/// <summary>
/// Entrega cada mensagem ao seu listener dentro de um escopo de injeção de dependência dedicado.
/// </summary>
/// <param name="scopeFactory">Fábrica de escopos de DI.</param>
/// <param name="logger">Logger do componente.</param>
internal sealed partial class MessageDispatcher(IServiceScopeFactory scopeFactory, ILogger<MessageDispatcher> logger)
    : IMessageDispatcher
{
    private delegate Task Invoker(object listener, object message, CancellationToken cancellationToken);

    private static readonly ConcurrentDictionary<Type, Invoker> Invokers = new();

    /// <inheritdoc />
    public async Task DispatchAsync(ListenerDescriptor listener, object message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(listener);
        ArgumentNullException.ThrowIfNull(message);

        using var scope = scopeFactory.CreateScope();
        var instance = scope.ServiceProvider.GetRequiredService(listener.ListenerType);
        var invoker = Invokers.GetOrAdd(listener.MessageType, CreateInvoker);

        LogDispatching(listener.ListenerType.Name, listener.Queue.Value);
        await invoker(instance, message, cancellationToken).ConfigureAwait(false);
    }

    private static Invoker CreateInvoker(Type messageType)
    {
        var method = typeof(MessageDispatcher)
            .GetMethod(nameof(InvokeTyped), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .MakeGenericMethod(messageType);

        return (Invoker)Delegate.CreateDelegate(typeof(Invoker), method);
    }

    private static Task InvokeTyped<TMessage>(object listener, object message, CancellationToken cancellationToken)
        where TMessage : class
        => ((IOracleAQListener<TMessage>)listener).HandleMessageAsync((TMessage)message, cancellationToken);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Entregando mensagem da fila '{QueueName}' ao listener '{ListenerName}'.")]
    private partial void LogDispatching(string listenerName, string queueName);
}

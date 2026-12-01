using Microsoft.Extensions.DependencyInjection;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Application.Options;
using SquareLabs.OracleAQ.Extensions.Domain.Models;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Strategies;

/// <summary>
/// Escolhe entre o consumo nativo de UDT e o consumo <c>RAW</c>/JSON conforme a versão Oracle configurada.
/// </summary>
/// <param name="options">Opções dos listeners.</param>
/// <param name="serviceProvider">Provedor usado para resolver as estratégias (singletons).</param>
internal sealed class DequeueStrategyFactory(OracleAQListenerOptions options, IServiceProvider serviceProvider)
    : IDequeueStrategyFactory
{
    /// <inheritdoc />
    public IDequeueStrategy Create(ListenerDescriptor listener)
    {
        ArgumentNullException.ThrowIfNull(listener);

        return options.UsesRawJson(listener.Queue)
            ? serviceProvider.GetRequiredService<RawJsonDequeueStrategy>()
            : serviceProvider.GetRequiredService<NativeUdtDequeueStrategy>();
    }
}

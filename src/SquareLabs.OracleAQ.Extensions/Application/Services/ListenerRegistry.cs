using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Domain.Models;

namespace SquareLabs.OracleAQ.Extensions.Application.Services;

/// <summary>
/// Implementação imutável de <see cref="IListenerRegistry"/>.
/// </summary>
/// <param name="listeners">Os listeners registrados na coleção de serviços.</param>
internal sealed class ListenerRegistry(IEnumerable<ListenerDescriptor> listeners) : IListenerRegistry
{
    /// <inheritdoc />
    public IReadOnlyList<ListenerDescriptor> Listeners { get; } = [.. listeners];
}

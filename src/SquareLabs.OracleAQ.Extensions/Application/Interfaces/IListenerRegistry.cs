using SquareLabs.OracleAQ.Extensions.Domain.Models;

namespace SquareLabs.OracleAQ.Extensions.Application.Interfaces;

/// <summary>
/// Catálogo dos listeners descobertos na aplicação.
/// </summary>
public interface IListenerRegistry
{
    /// <summary>Obtém os listeners descobertos.</summary>
    IReadOnlyList<ListenerDescriptor> Listeners { get; }
}

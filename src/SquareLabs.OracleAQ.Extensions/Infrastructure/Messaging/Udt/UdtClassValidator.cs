using System.Reflection;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Types;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;
using SquareLabs.OracleAQ.Extensions.Domain.Models;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Udt;

/// <summary>
/// Valida que cada mensagem <c>[OracleUdt]</c> possui a classe UDT gerada e utilizável pelo driver.
/// </summary>
/// <param name="logger">Logger do componente.</param>
internal sealed partial class UdtClassValidator(ILogger<UdtClassValidator> logger) : IUdtClassValidator
{
    /// <inheritdoc />
    public void Validate(IEnumerable<ListenerDescriptor> listeners)
    {
        ArgumentNullException.ThrowIfNull(listeners);

        foreach (var listener in listeners)
        {
            var udtClass = FindUdtClass(listener)
                ?? throw new OracleAQConfigurationException(
                    $"Não foi encontrada a classe UDT do tipo '{listener.UdtType}' no assembly '{listener.MessageType.Assembly.GetName().Name}'. " +
                    $"Confirme que o pacote SquareLabs.OracleAQ.Extensions está referenciado como analyzer (source generator) no projeto de '{listener.MessageType.Name}'.");

            try
            {
                _ = Activator.CreateInstance(udtClass);
            }
            catch (Exception ex)
            {
                throw new OracleAQConfigurationException($"Não foi possível instanciar a classe UDT '{udtClass.FullName}'.", ex);
            }

            LogUdtReady(listener.UdtType.Value, udtClass.FullName ?? udtClass.Name);
        }
    }

    private static Type? FindUdtClass(ListenerDescriptor listener)
    {
        Type[] candidates;
        try
        {
            candidates = listener.MessageType.Assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            candidates = [.. ex.Types.Where(t => t is not null)!];
        }

        return candidates.FirstOrDefault(t =>
            t is { IsClass: true, IsAbstract: false }
            && typeof(IOracleCustomType).IsAssignableFrom(t)
            && typeof(IOracleCustomTypeFactory).IsAssignableFrom(t)
            && typeof(IOracleUdtPayload).IsAssignableFrom(t)
            && string.Equals(t.GetCustomAttribute<OracleCustomTypeMappingAttribute>()?.UdtTypeName, listener.UdtType.Value, StringComparison.OrdinalIgnoreCase));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "UDT Oracle '{UdtType}' pronto para uso com a classe '{UdtClass}'.")]
    private partial void LogUdtReady(string udtType, string udtClass);
}

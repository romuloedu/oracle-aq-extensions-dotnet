using System.Reflection;
using SquareLabs.OracleAQ.Extensions.Domain.Attributes;
using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;
using SquareLabs.OracleAQ.Extensions.Domain.Models;
using SquareLabs.OracleAQ.Extensions.Domain.ValueObjects;

namespace SquareLabs.OracleAQ.Extensions.Application.Services;

/// <summary>
/// Localiza, por reflexão, as classes que implementam <see cref="IOracleAQListener{TMessage}"/>.
/// </summary>
public static class ListenerDiscovery
{
    /// <summary>
    /// Percorre os assemblies informados e cria um <see cref="ListenerDescriptor"/> para cada listener encontrado.
    /// </summary>
    /// <param name="assemblies">Assemblies a inspecionar.</param>
    /// <returns>Os listeners encontrados, ordenados pelo nome do tipo.</returns>
    /// <exception cref="OracleAQConfigurationException">
    /// Um listener não possui <see cref="OracleAQListenerAttribute"/>, declara uma fila inválida,
    /// implementa a interface mais de uma vez, ou usa uma mensagem sem construtor público sem parâmetros
    /// ou sem <see cref="OracleUdtAttribute"/>.
    /// </exception>
    public static IReadOnlyList<ListenerDescriptor> Discover(IEnumerable<Assembly> assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);

        return DiscoverTypes(assemblies.Distinct().SelectMany(GetLoadableTypes));
    }

    /// <summary>
    /// Cria os descritores dos tipos informados que implementam <see cref="IOracleAQListener{TMessage}"/>.
    /// </summary>
    /// <param name="types">Tipos candidatos.</param>
    /// <returns>Os listeners encontrados, ordenados pelo nome do tipo.</returns>
    internal static IReadOnlyList<ListenerDescriptor> DiscoverTypes(IEnumerable<Type> types)
        => types
            .Where(IsListenerCandidate)
            .OrderBy(t => t.FullName, StringComparer.Ordinal)
            .Select(Describe)
            .ToList();

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t is not null)!;
        }
    }

    private static bool IsListenerCandidate(Type type)
        => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }
           && type.GetInterfaces().Any(IsListenerInterface);

    private static bool IsListenerInterface(Type type)
        => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IOracleAQListener<>);

    /// <summary>
    /// Cria o descritor de um tipo de listener, validando atributo, interface, fila e mensagem.
    /// </summary>
    /// <param name="listenerType">Tipo do listener.</param>
    /// <returns>O descritor do listener.</returns>
    internal static ListenerDescriptor Describe(Type listenerType)
    {
        var attribute = listenerType.GetCustomAttribute<OracleAQListenerAttribute>()
            ?? throw new OracleAQConfigurationException(
                $"A classe '{listenerType.FullName}' implementa IOracleAQListener<T>, mas não possui o atributo [OracleAQListener(\"FILA\")].");

        var interfaces = listenerType.GetInterfaces().Where(IsListenerInterface).ToList();
        if (interfaces.Count != 1)
        {
            throw new OracleAQConfigurationException(
                $"A classe '{listenerType.FullName}' deve implementar IOracleAQListener<T> exatamente uma vez (encontradas: {interfaces.Count}).");
        }

        var messageType = interfaces[0].GetGenericArguments()[0];
        if (messageType.GetConstructor(Type.EmptyTypes) is null)
        {
            throw new OracleAQConfigurationException(
                $"O tipo de mensagem '{messageType.FullName}' do listener '{listenerType.Name}' precisa de um construtor público sem parâmetros.");
        }

        var queue = OracleIdentifier.TryParse(attribute.QueueName, out var parsed)
            ? parsed
            : throw new OracleAQConfigurationException(
                $"O listener '{listenerType.Name}' declara a fila '{attribute.QueueName}', que não é um identificador Oracle válido.");

        var udtAttribute = messageType.GetCustomAttribute<OracleUdtAttribute>()
            ?? throw new OracleAQConfigurationException(
                $"O tipo de mensagem '{messageType.FullName}' do listener '{listenerType.Name}' precisa do atributo [OracleUdt(\"SCHEMA.TIPO\")].");

        var udtType = OracleIdentifier.TryParse(udtAttribute.UdtTypeName, out var parsedUdt)
            ? parsedUdt
            : throw new OracleAQConfigurationException(
                $"A mensagem '{messageType.Name}' declara o tipo '{udtAttribute.UdtTypeName}', que não é um identificador Oracle válido.");

        return new ListenerDescriptor(listenerType, messageType, queue, udtType);
    }
}

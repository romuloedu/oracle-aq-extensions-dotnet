using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Application.Options;
using SquareLabs.OracleAQ.Extensions.Application.Services;
using SquareLabs.OracleAQ.Extensions.Domain.Exceptions;
using SquareLabs.OracleAQ.Extensions.Domain.Models;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Data;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Hosting;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Mapping;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Strategies;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Udt;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure;

/// <summary>
/// Métodos de extensão para registrar os listeners Oracle AQ na injeção de dependência.
/// </summary>
public static class OracleAQServiceCollectionExtensions
{
    /// <summary>
    /// Descobre os listeners dos assemblies informados e registra o serviço em segundo plano que os executa.
    /// </summary>
    /// <param name="services">A coleção de serviços.</param>
    /// <param name="configureOptions">Configuração das <see cref="OracleAQListenerOptions"/>.</param>
    /// <param name="assemblies">
    /// Assemblies a inspecionar. Quando omitido, usa o assembly de entrada da aplicação.
    /// </param>
    /// <returns>A mesma coleção, para encadeamento.</returns>
    /// <exception cref="OracleAQConfigurationException">Nenhum assembly pôde ser determinado ou há um listener inválido.</exception>
    public static IServiceCollection AddOracleAQListeners(
        this IServiceCollection services,
        Action<OracleAQListenerOptions> configureOptions,
        params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configureOptions);

        var toScan = assemblies is { Length: > 0 }
            ? assemblies
            : [Assembly.GetEntryAssembly()
                ?? throw new OracleAQConfigurationException("Não foi possível determinar o assembly para localizar listeners Oracle AQ. Informe-o explicitamente.")];

        return AddCore(services, configureOptions, ListenerDiscovery.Discover(toScan));
    }

    /// <summary>
    /// Registra um único listener explicitamente, sem varredura de assemblies.
    /// </summary>
    /// <typeparam name="TListener">Classe que implementa <c>IOracleAQListener&lt;T&gt;</c> e possui <c>[OracleAQListener]</c>.</typeparam>
    /// <param name="services">A coleção de serviços.</param>
    /// <param name="configureOptions">Configuração das <see cref="OracleAQListenerOptions"/>.</param>
    /// <returns>A mesma coleção, para encadeamento.</returns>
    /// <exception cref="OracleAQConfigurationException">O listener é inválido.</exception>
    public static IServiceCollection AddOracleAQListener<TListener>(
        this IServiceCollection services,
        Action<OracleAQListenerOptions> configureOptions)
        where TListener : class
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configureOptions);

        return AddCore(services, configureOptions, ListenerDiscovery.DiscoverTypes([typeof(TListener)]));
    }

    private static IServiceCollection AddCore(
        IServiceCollection services,
        Action<OracleAQListenerOptions> configureOptions,
        IReadOnlyList<ListenerDescriptor> descriptors)
    {
        services.AddOptions<OracleAQListenerOptions>().Configure(configureOptions);
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<OracleAQListenerOptions>, OracleAQListenerOptionsValidator>());
        services.TryAddSingleton(sp => sp.GetRequiredService<IOptions<OracleAQListenerOptions>>().Value);

        services.TryAddSingleton<IUdtMapper, UdtMapper>();
        services.TryAddSingleton<IUdtTypeRegistrar, UdtTypeRegistrar>();
        services.TryAddSingleton<IOracleConnectionFactory, OracleConnectionFactory>();
        services.TryAddSingleton<IQueuePayloadTypeResolver, QueuePayloadTypeResolver>();
        services.TryAddSingleton<NativeUdtDequeueStrategy>();
        services.TryAddSingleton<PlSqlUdtDequeueStrategy>();
        services.TryAddSingleton<IDequeueStrategyFactory, DequeueStrategyFactory>();
        services.TryAddSingleton<IMessageDispatcher, MessageDispatcher>();
        services.TryAddSingleton<IQueueConsumer, QueueConsumer>();
        services.TryAddSingleton<IListenerRegistry, ListenerRegistry>();

        foreach (var descriptor in descriptors)
        {
            var alreadyRegistered = services.Any(d =>
                d.ServiceType == typeof(ListenerDescriptor)
                && d.ImplementationInstance is ListenerDescriptor existing
                && existing.ListenerType == descriptor.ListenerType);

            if (!alreadyRegistered)
            {
                services.AddSingleton(descriptor);
            }

            services.TryAddScoped(descriptor.ListenerType);
        }

        if (descriptors.Count > 0)
        {
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, OracleAQHostedService>());
        }

        return services;
    }
}

using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure
{
    /// <summary>
    /// Options for configuring Oracle AQ listeners.
    /// </summary>
    public class OracleAQListenerOptions
    {
        public string ConnectionStringName { get; set; } = "DefaultConnection";

        // Um dicionário para guardar os mapeamentos: "NOME_DO_TIPO_ORACLE" -> Tipo da Classe Factory
        public Dictionary<string, string> QueueToUdtMap { get; } = [];

        /// <summary>
        /// Registra um mapeamento entre o nome da fila e o nome do tipo UDT Oracle.
        /// O nome da fila e o nome do tipo UDT são armazenados em maiúsculas para garantir a consistência.
        /// </summary>
        /// <param name="queueName">O nome da fila no Oracle AQ.</param>
        /// <param name="udtTypeName">O nome do tipo UDT no Oracle.</param>
        public void RegisterQueueUdt(string queueName, string udtTypeName)
        {
            QueueToUdtMap[queueName.ToUpperInvariant()] = udtTypeName.ToUpperInvariant();
        }
    }

    public static class DependencyInjection
    {
        public static IServiceCollection AddOracleAQListeners(this IServiceCollection services,
        Action<OracleAQListenerOptions> configureOptions,
        Assembly? assemblyToScan = null)
        {
            assemblyToScan ??= Assembly.GetEntryAssembly();

            if (assemblyToScan == null)
                throw new InvalidOperationException("Could not determine the assembly to scan for Oracle AQ listeners.");

            services.Configure(configureOptions);
            services.AddSingleton(resolver => resolver.GetRequiredService<IOptions<OracleAQListenerOptions>>().Value);
            services.AddSingleton<IUdtMapper, UdtMapper>();

            var listenerTypes = assemblyToScan.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && t.GetInterfaces()
                .Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IOracleAQListener<>)))
                .ToList();

            foreach (var listenerType in listenerTypes)
            {
                services.AddScoped(listenerType);
                services.AddSingleton(typeof(IOracleAQListenerMarker), listenerType);
            }

            if (listenerTypes.Any())
            {
                services.AddHostedService<OracleAQOrchestratorService>();
            }

            return services;
        }
    }
}
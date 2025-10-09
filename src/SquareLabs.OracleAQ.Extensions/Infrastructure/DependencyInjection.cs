using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure
{
    /// <summary>
    /// Opções para configuração de listeners Oracle AQ.
    /// </summary>
    public class OracleAQListenerOptions
    {
        /// <summary>
        /// Nome da string de conexão a ser utilizada. Padrão: "DefaultConnection".
        /// </summary>
        public string ConnectionStringName { get; set; } = "DefaultConnection";

        /// <summary>
        /// Um dicionário para guardar os mapeamentos: "NOME_DO_TIPO_ORACLE" -> Tipo da Classe Factory
        /// </summary>
        public Dictionary<string, string> QueueToUdtMap { get; } = [];

        /// <summary>
        /// Habilita modo de compatibilidade com Oracle 10g.
        /// Quando verdadeiro, usa abordagens que contornam limitações de versões legadas do Oracle.
        /// </summary>
        public bool UseOracle10gCompatibilityMode { get; set; } = false;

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

        /// <summary>
        /// Registra um mapeamento entre o nome da fila e o nome do tipo UDT Oracle com schema/owner.
        /// </summary>
        /// <param name="queueName">O nome da fila no Oracle AQ.</param>
        /// <param name="udtTypeName">O nome do tipo UDT no Oracle.</param>
        /// <param name="schemaOwner">O schema/owner do tipo UDT.</param>
        public void RegisterQueueUdtWithSchema(string queueName, string udtTypeName, string schemaOwner)
        {
            var fullUdtName = $"{schemaOwner}.{udtTypeName}";
            QueueToUdtMap[queueName.ToUpperInvariant()] = fullUdtName.ToUpperInvariant();
        }
    }

    /// <summary>
    /// Métodos de extensão para injeção de dependência relacionados ao Oracle AQ.
    /// </summary>
    public static class DependencyInjection
    {
        /// <summary>
        /// Adiciona serviços Oracle AQ listeners ao contêiner de injeção de dependência.
        /// </summary>
        /// <param name="services">A coleção de serviços.</param>
        /// <param name="configureOptions">Ação para configurar as opções do Oracle AQ listener.</param>
        /// <param name="assemblyToScan">Assembly a ser escaneado em busca de listeners. Se nulo, usa o assembly de entrada.</param>
        /// <returns>A coleção de serviços para encadeamento.</returns>
        public static IServiceCollection AddOracleAQListeners(this IServiceCollection services,
        Action<OracleAQListenerOptions> configureOptions,
        Assembly? assemblyToScan = null)
        {
            assemblyToScan ??= Assembly.GetEntryAssembly();

            if (assemblyToScan == null)
                throw new InvalidOperationException("Não foi possível determinar o assembly para escanear em busca de listeners Oracle AQ.");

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
                services.AddSingleton<IHostedService>(serviceProvider =>
                {
                    var opts = serviceProvider.GetRequiredService<OracleAQListenerOptions>();
                    if (opts.UseOracle10gCompatibilityMode)
                    {
                        return new Oracle10gCompatibleAQOrchestratorService(
                            serviceProvider,
                            serviceProvider.GetRequiredService<ILogger<Oracle10gCompatibleAQOrchestratorService>>(),
                            serviceProvider.GetRequiredService<IConfiguration>(),
                            opts
                        );
                    }
                    else
                    {
                        return new OracleAQOrchestratorService(
                            serviceProvider,
                            serviceProvider.GetRequiredService<ILogger<OracleAQOrchestratorService>>(),
                            serviceProvider.GetRequiredService<IConfiguration>(),
                            opts
                        );
                    }
                });
            }
            return services;
        }
    }
}
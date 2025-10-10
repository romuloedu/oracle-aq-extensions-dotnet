using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Domain.Attributes;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging
{
    /// <summary>
    /// Serviço orquestrador para gerenciar operações de mensageria Oracle AQ.
    /// </summary>
    /// <remarks>
    /// Inicializa uma nova instância da classe <see cref="OracleAQOrchestratorService"/>.
    /// </remarks>
    /// <param name="serviceProvider">O provedor de serviços.</param>
    /// <param name="logger">O logger para este serviço.</param>
    /// <param name="configuration">A configuração da aplicação.</param>
    /// <param name="listenerOptions">As opções de configuração do listener.</param>
    internal class OracleAQOrchestratorService(IServiceProvider serviceProvider,
    ILogger<OracleAQOrchestratorService> logger,
    IConfiguration configuration,
    OracleAQListenerOptions listenerOptions) : BackgroundService
    {
        protected readonly IServiceProvider ServiceProvider = serviceProvider;
        protected readonly ILogger Logger = logger;
        protected readonly OracleAQListenerOptions ListenerOptions = listenerOptions;
        protected readonly IConfiguration Configuration = configuration;
        protected readonly List<ListenerInfo> Listeners = [];

        /// <summary>
        /// Executa o serviço em segundo plano.
        /// </summary>
        /// <param name="stoppingToken">Um token para monitorar solicitações de cancelamento.</param>
        /// <returns>Uma tarefa que representa a operação do serviço em segundo plano.</returns>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Logger.LogInformation("Orquestrador Oracle AQ iniciando.");

            // Registra os UDTs Oracle automaticamente
            RegisterOracleUdtTypes();

            using var scope = ServiceProvider.CreateScope();
            var listenerMarkers = scope.ServiceProvider.GetServices<IOracleAQListenerMarker>();

            foreach (var marker in listenerMarkers)
            {
                var listenerType = marker.GetType();

                var listenerAttribute = listenerType.GetCustomAttribute<OracleAQListenerAttribute>();
                if (listenerAttribute is null)
                {
                    Logger.LogWarning("A classe listener '{ListenerName}' não possui o atributo [OracleAQListener] e será ignorada.", listenerType.Name);
                    continue; // Pula para o próximo listener
                }

                string queueName = listenerAttribute.QueueName;
                var interfaceType = listenerType.GetInterfaces()
                .First(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IOracleAQListener<>));
                var messageType = interfaceType.GetGenericArguments()[0];

                Listeners.Add(new ListenerInfo(listenerType, queueName, messageType));
                Logger.LogInformation("Listener '{ListenerName}' descoberto para a fila '{QueueName}'.", listenerType.Name, queueName);
            }

            if (!Listeners.Any())
            {
                Logger.LogWarning("Nenhum listener que implementa IOracleAQListener<T> foi encontrado ou registrado.");
                return;
            }

            var tasks = Listeners.Select(info => Task.Run(() => RunListenerLoopAsync(info, stoppingToken), stoppingToken));
            await Task.WhenAll(tasks);
        }

        /// <summary>
        /// Executa o loop do listener para um listener específico.
        /// Escuta continuamente por mensagens e as processa até que o cancelamento seja solicitado.
        /// </summary>
        /// <param name="listenerInfo">As informações do listener.</param>
        /// <param name="stoppingToken">Um token para monitorar solicitações de cancelamento.</param>
        /// <returns>Uma tarefa que representa a operação do loop do listener.</returns>
        protected virtual async Task RunListenerLoopAsync(ListenerInfo listenerInfo, CancellationToken stoppingToken)
        {
            Logger.LogInformation("Iniciando loop para o listener '{ListenerName}' na fila '{QueueName}'.",
             listenerInfo.ListenerType.Name, listenerInfo.QueueName);

            if (!ListenerOptions.QueueToUdtMap.TryGetValue(listenerInfo.QueueName.ToUpper(), out var udtTypeName))
            {
                Logger.LogError("Não foi encontrado um mapeamento de UDT para a fila '{QueueName}'. Registre-o usando options.RegisterQueueUdt().",
                listenerInfo.QueueName);
                return;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    string connectionString = Configuration.GetConnectionString(ListenerOptions.ConnectionStringName)
                    ?? throw new InvalidOperationException($"A string de conexão '{ListenerOptions.ConnectionStringName}' não foi encontrada na configuração.");

                    using var connection = new OracleConnection(connectionString);
                    await connection.OpenAsync(stoppingToken);

                    var dequeueOptions = new OracleAQDequeueOptions
                    {
                        Wait = -1,
                        Visibility = OracleAQVisibilityMode.OnCommit,
                        DequeueMode = OracleAQDequeueMode.Remove,
                        NavigationMode = OracleAQNavigationMode.FirstMessage
                    };

                    Logger.LogInformation("Conexão estabelecida para a fila '{QueueName}'. Aguardando mensagens...", listenerInfo.QueueName);
                    Logger.LogDebug("Tipo UDT configurado: '{UdtTypeName}' para a fila '{QueueName}'", udtTypeName, listenerInfo.QueueName);

                    while (!stoppingToken.IsCancellationRequested && connection.State == System.Data.ConnectionState.Open)
                    {
                        using var tx = await connection.BeginTransactionAsync(stoppingToken);
                        using var queue = new OracleAQQueue(listenerInfo.QueueName, connection,
                        OracleAQMessageType.Udt, udtTypeName);

                        Logger.LogDebug("Tentando fazer dequeue da fila '{QueueName}' com tipo UDT '{UdtTypeName}'...",
                            listenerInfo.QueueName, udtTypeName);

                        var message = queue.Dequeue(dequeueOptions); if (message?.Payload is not null)
                        {
                            Logger.LogDebug("Mensagem recebida da fila '{QueueName}'.", listenerInfo.QueueName);
                            using var messageScope = ServiceProvider.CreateScope();

                            var listenerInstance = messageScope.ServiceProvider.GetRequiredService(listenerInfo.ListenerType);
                            var mapper = messageScope.ServiceProvider.GetRequiredService<IUdtMapper>();

                            object messageObject = MapPayload(mapper, message.Payload, listenerInfo.MessageType);

                            var handleMethod = listenerInfo.ListenerType.GetMethod(nameof(IOracleAQListener<object>.HandleMessageAsync))!;
                            var task = (Task)handleMethod.Invoke(listenerInstance, new[] { messageObject, stoppingToken })!;
                            await task;

                            await tx.CommitAsync(stoppingToken);
                        }
                        else
                        {
                            await tx.RollbackAsync(stoppingToken);
                        }
                    }
                }
                catch (Exception exc)
                {
                    Logger.LogError(exc, "Ocorreram erros ao processar os eventos da fila");
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
            }
        }

        /// <summary>
        /// Mapeia um payload para o tipo de mensagem especificado usando o mapeador fornecido.
        /// </summary>
        /// <param name="mapper">O mapeador UDT a ser usado.</param>
        /// <param name="payload">O payload a ser mapeado.</param>
        /// <param name="messageType">O tipo de destino para o mapeamento.</param>
        /// <returns>O objeto mapeado do tipo especificado.</returns>
        protected static object MapPayload(IUdtMapper mapper, object payload, Type messageType)
        {
            // Encontra o método "Map" na interface IUdtMapper
            var mapMethodInfo = typeof(IUdtMapper).GetMethod(nameof(IUdtMapper.Map))!;

            // Cria uma referência ao método genérico específico para o nosso tipo de mensagem (ex: Map<ChamadaSenhaMessage>)
            var genericMapMethod = mapMethodInfo.MakeGenericMethod(messageType);

            // Invoca o método, passando a instância do mapper e o payload como argumento
            return genericMapMethod.Invoke(mapper, new[] { payload })!;
        }

        /// <summary>
        /// Registra automaticamente os tipos UDT Oracle encontrados no assembly da aplicação.
        /// </summary>
        protected virtual void RegisterOracleUdtTypes()
        {
            try
            {
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();

                foreach (var assembly in assemblies)
                {
                    RegisterUdtTypesFromAssembly(assembly);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Erro ao registrar tipos UDT Oracle automaticamente.");
            }
        }

        /// <summary>
        /// Registra tipos UDT de um assembly específico.
        /// </summary>
        /// <param name="assembly">O assembly a ser processado.</param>
        protected virtual void RegisterUdtTypesFromAssembly(Assembly assembly)
        {
            try
            {
                var udtTypes = GetUdtTypesFromAssembly(assembly);

                foreach (var udtType in udtTypes)
                {
                    RegisterSingleUdtType(assembly, udtType);
                }
            }
            catch (ReflectionTypeLoadException ex)
            {
                Logger.LogDebug(ex, "Não foi possível carregar tipos do assembly '{AssemblyName}'", assembly.FullName);
            }
        }

        /// <summary>
        /// Obtém tipos UDT de um assembly.
        /// </summary>
        /// <param name="assembly">O assembly a ser processado.</param>
        /// <returns>Lista de tipos UDT encontrados.</returns>
        protected static List<Type> GetUdtTypesFromAssembly(Assembly assembly)
        {
            return assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract &&
                       typeof(IOracleCustomType).IsAssignableFrom(t) &&
                       t.GetCustomAttribute<OracleCustomTypeMappingAttribute>() != null)
                .ToList();
        }

        /// <summary>
        /// Registra um único tipo UDT.
        /// </summary>
        /// <param name="assembly">O assembly onde buscar a factory.</param>
        /// <param name="udtType">O tipo UDT a ser registrado.</param>
        protected virtual void RegisterSingleUdtType(Assembly assembly, Type udtType)
        {
            var mappingAttribute = udtType.GetCustomAttribute<OracleCustomTypeMappingAttribute>();
            if (mappingAttribute == null) return;

            var factoryType = FindFactoryType(assembly, udtType);

            if (factoryType != null)
            {
                try
                {
                    // Força a criação de uma instância do UDT para garantir que ele seja reconhecido
                    // pelo Oracle Client. Isso é necessário para que o mapeamento funcione corretamente.
                    _ = Activator.CreateInstance(udtType);
                    _ = Activator.CreateInstance(factoryType);

                    Logger.LogInformation("UDT Oracle '{UdtTypeName}' carregado com sucesso para o tipo '{UdtType}' usando factory '{FactoryType}'.",
                        mappingAttribute.UdtTypeName, udtType.Name, factoryType.Name);
                }
                catch (Exception ex)
                {
                    Logger.LogWarning(ex, "Falha ao carregar UDT '{UdtTypeName}'. " +
                        "Certifique-se de que o tipo UDT está corretamente implementado.",
                        mappingAttribute.UdtTypeName);
                }
            }
            else
            {
                Logger.LogWarning("Factory não encontrada para o UDT '{UdtTypeName}' (tipo: {UdtType}). " +
                    "Certifique-se de que existe uma classe '{ExpectedFactoryName}' que implementa IOracleCustomTypeFactory.",
                    mappingAttribute.UdtTypeName, udtType.Name, $"{udtType.Name}Factory");
            }
        }

        /// <summary>
        /// Encontra o tipo de factory para um UDT.
        /// </summary>
        /// <param name="assembly">O assembly onde buscar.</param>
        /// <param name="udtType">O tipo UDT.</param>
        /// <returns>O tipo de factory encontrado ou null.</returns>
        protected static Type? FindFactoryType(Assembly assembly, Type udtType)
        {
            return assembly.GetTypes()
                .FirstOrDefault(t => t.IsClass && !t.IsAbstract &&
                               typeof(IOracleCustomTypeFactory).IsAssignableFrom(t) &&
                               t.Name == $"{udtType.Name}Factory");
        }
    }

    /// <summary>
    /// Contém informações sobre um listener, incluindo seu tipo, nome da fila associada e tipo de mensagem.
    /// </summary>
    /// <param name="ListenerType">O tipo do listener.</param>
    /// <param name="QueueName">O nome da fila associada.</param>
    /// <param name="MessageType">O tipo da mensagem sendo processada.</param>
    internal sealed record ListenerInfo(Type ListenerType, string QueueName, Type MessageType);

    /// <summary>
    /// Interface marcadora para serviços de listener Oracle AQ.
    /// </summary>
    public interface IOracleAQListenerMarker { }
}
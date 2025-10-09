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
    /// Serviço orquestrador compatível com Oracle 10g para gerenciar operações de mensageria Oracle AQ.
    /// Esta versão contorna limitações de compatibilidade com versões legadas do Oracle.
    /// </summary>
    /// <remarks>
    /// Inicializa uma nova instância da classe <see cref="Oracle10gCompatibleAQOrchestratorService"/>.
    /// </remarks>
    /// <param name="serviceProvider">O provedor de serviços.</param>
    /// <param name="logger">O logger para este serviço.</param>
    /// <param name="configuration">A configuração da aplicação.</param>
    /// <param name="listenerOptions">As opções de configuração do listener.</param>
    internal class Oracle10gCompatibleAQOrchestratorService(IServiceProvider serviceProvider,
    ILogger<Oracle10gCompatibleAQOrchestratorService> logger,
    IConfiguration configuration,
    OracleAQListenerOptions listenerOptions) : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider = serviceProvider;
        private readonly ILogger<Oracle10gCompatibleAQOrchestratorService> _logger = logger;
        private readonly OracleAQListenerOptions _listenerOptions = listenerOptions;
        private readonly IConfiguration _configuration = configuration;
        private readonly List<ListenerInfo> _listeners = [];

        /// <summary>
        /// Executa o serviço em segundo plano.
        /// </summary>
        /// <param name="stoppingToken">Um token para monitorar solicitações de cancelamento.</param>
        /// <returns>Uma tarefa que representa a operação do serviço em segundo plano.</returns>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Orquestrador Oracle AQ (Compatível com 10g) iniciando.");

            // Registra os UDTs Oracle automaticamente para versões compatíveis
            RegisterOracleUdtTypesLegacy();

            using var scope = _serviceProvider.CreateScope();
            var listenerMarkers = scope.ServiceProvider.GetServices<IOracleAQListenerMarker>();

            foreach (var marker in listenerMarkers)
            {
                var listenerType = marker.GetType();

                var listenerAttribute = listenerType.GetCustomAttribute<OracleAQListenerAttribute>();
                if (listenerAttribute is null)
                {
                    _logger.LogWarning("A classe listener '{ListenerName}' não possui o atributo [OracleAQListener] e será ignorada.", listenerType.Name);
                    continue; // Pula para o próximo listener
                }

                string queueName = listenerAttribute.QueueName;
                var interfaceType = listenerType.GetInterfaces()
                .First(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IOracleAQListener<>));
                var messageType = interfaceType.GetGenericArguments()[0];

                _listeners.Add(new ListenerInfo(listenerType, queueName, messageType));
                _logger.LogInformation("Listener '{ListenerName}' descoberto para a fila '{QueueName}'.", listenerType.Name, queueName);
            }

            if (!_listeners.Any())
            {
                _logger.LogWarning("Nenhum listener que implementa IOracleAQListener<T> foi encontrado ou registrado.");
                return;
            }

            var tasks = _listeners.Select(info => Task.Run(() => RunListenerLoopAsync(info, stoppingToken), stoppingToken));
            await Task.WhenAll(tasks);
        }

        /// <summary>
        /// Executa o loop do listener para um listener específico usando abordagem compatível com Oracle 10g.
        /// </summary>
        /// <param name="listenerInfo">As informações do listener.</param>
        /// <param name="stoppingToken">Um token para monitorar solicitações de cancelamento.</param>
        /// <returns>Uma tarefa que representa a operação do loop do listener.</returns>
        private async Task RunListenerLoopAsync(ListenerInfo listenerInfo, CancellationToken stoppingToken)
        {
            _logger.LogInformation("Iniciando loop para o listener '{ListenerName}' na fila '{QueueName}' (modo compatível Oracle 10g).",
             listenerInfo.ListenerType.Name, listenerInfo.QueueName);

            if (!_listenerOptions.QueueToUdtMap.TryGetValue(listenerInfo.QueueName.ToUpper(), out var udtTypeName))
            {
                _logger.LogError("Não foi encontrado um mapeamento de UDT para a fila '{QueueName}'. Registre-o usando options.RegisterQueueUdt().",
                listenerInfo.QueueName);
                return;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    string connectionString = _configuration.GetConnectionString(_listenerOptions.ConnectionStringName)
                    ?? throw new InvalidOperationException($"A string de conexão '{_listenerOptions.ConnectionStringName}' não foi encontrada na configuração.");

                    using var connection = new OracleConnection(connectionString);
                    await connection.OpenAsync(stoppingToken);

                    _logger.LogInformation("Conexão estabelecida para a fila '{QueueName}'. Aguardando mensagens...", listenerInfo.QueueName);
                    _logger.LogDebug("Tipo UDT configurado: '{UdtTypeName}' para a fila '{QueueName}' (modo 10g)", udtTypeName, listenerInfo.QueueName);

                    while (!stoppingToken.IsCancellationRequested && connection.State == System.Data.ConnectionState.Open)
                    {
                        using var tx = await connection.BeginTransactionAsync(stoppingToken);

                        try
                        {
                            // Para Oracle 10g, usamos uma abordagem mais simples sem especificar o tipo UDT
                            // no construtor da queue, pois o GET_TYPE_SHAPE não está disponível
                            using var queue = new OracleAQQueue(listenerInfo.QueueName, connection);

                            var dequeueOptions = new OracleAQDequeueOptions
                            {
                                Wait = 10,
                                Visibility = OracleAQVisibilityMode.OnCommit,
                                DequeueMode = OracleAQDequeueMode.Remove,
                                NavigationMode = OracleAQNavigationMode.FirstMessage
                            };

                            _logger.LogDebug("Tentando fazer dequeue da fila '{QueueName}' (modo compatível 10g)...",
                                listenerInfo.QueueName);

                            var message = queue.Dequeue(dequeueOptions);

                            if (message?.Payload is not null)
                            {
                                _logger.LogDebug("Mensagem recebida da fila '{QueueName}'.", listenerInfo.QueueName);
                                using var messageScope = _serviceProvider.CreateScope();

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
                        catch (OracleException oex) when (oex.Number == 6550 && oex.Message.Contains("GET_TYPE_SHAPE"))
                        {
                            // Erro específico do Oracle 10g com GET_TYPE_SHAPE
                            _logger.LogWarning(oex, "Detectado erro de incompatibilidade Oracle 10g. Tentando abordagem alternativa...");
                            await tx.RollbackAsync(stoppingToken);

                            // Tenta uma abordagem ainda mais simples para Oracle 10g
                            await ProcessMessageWithRawApproach(connection, listenerInfo, stoppingToken);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Erro ao processar mensagem da fila '{QueueName}'", listenerInfo.QueueName);
                            await tx.RollbackAsync(stoppingToken);
                            throw;
                        }
                    }
                }
                catch (Exception exc)
                {
                    _logger.LogError(exc, "Ocorreram erros ao processar os eventos da fila '{QueueName}'", listenerInfo.QueueName);
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
            }
        }

        /// <summary>
        /// Processa mensagem usando abordagem raw para máxima compatibilidade com Oracle 10g.
        /// </summary>
        /// <param name="connection">Conexão Oracle.</param>
        /// <param name="listenerInfo">Informações do listener.</param>
        /// <param name="stoppingToken">Token de cancelamento.</param>
        private async Task ProcessMessageWithRawApproach(OracleConnection connection, ListenerInfo listenerInfo, CancellationToken stoppingToken)
        {
            try
            {
                _logger.LogDebug("Usando abordagem raw para Oracle 10g na fila '{QueueName}'", listenerInfo.QueueName);

                using var command = connection.CreateCommand();
                command.CommandText = $@"
                    DECLARE
                        dequeue_options    DBMS_AQ.DEQUEUE_OPTIONS_T;
                        message_properties DBMS_AQ.MESSAGE_PROPERTIES_T;
                        message_handle     RAW(16);
                        message            {_listenerOptions.QueueToUdtMap[listenerInfo.QueueName.ToUpper()]};
                    BEGIN
                        dequeue_options.wait := 10;
                        dequeue_options.visibility := DBMS_AQ.ON_COMMIT;
                        
                        DBMS_AQ.DEQUEUE(
                            queue_name         => '{listenerInfo.QueueName}',
                            dequeue_options    => dequeue_options,
                            message_properties => message_properties,
                            payload            => message,
                            msgid              => message_handle
                        );
                        
                        :payload := message;
                    EXCEPTION
                        WHEN NO_DATA_FOUND THEN
                            :payload := NULL;
                    END;";

                var payloadParam = new OracleParameter("payload", OracleDbType.Object)
                {
                    Direction = System.Data.ParameterDirection.Output,
                    UdtTypeName = _listenerOptions.QueueToUdtMap[listenerInfo.QueueName.ToUpper()]
                };
                command.Parameters.Add(payloadParam);

                using var tx = await connection.BeginTransactionAsync(stoppingToken);

                await command.ExecuteNonQueryAsync(stoppingToken);

                if (payloadParam.Value != null && payloadParam.Value != DBNull.Value)
                {
                    _logger.LogDebug("Mensagem obtida via abordagem raw da fila '{QueueName}'", listenerInfo.QueueName);

                    using var messageScope = _serviceProvider.CreateScope();
                    var listenerInstance = messageScope.ServiceProvider.GetRequiredService(listenerInfo.ListenerType);
                    var mapper = messageScope.ServiceProvider.GetRequiredService<IUdtMapper>();

                    object messageObject = MapPayload(mapper, payloadParam.Value, listenerInfo.MessageType);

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
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro na abordagem raw para fila '{QueueName}'", listenerInfo.QueueName);
                throw;
            }
        }

        /// <summary>
        /// Mapeia um payload para o tipo de mensagem especificado usando o mapeador fornecido.
        /// </summary>
        /// <param name="mapper">O mapeador UDT a ser usado.</param>
        /// <param name="payload">O payload a ser mapeado.</param>
        /// <param name="messageType">O tipo de destino para o mapeamento.</param>
        /// <returns>O objeto mapeado do tipo especificado.</returns>
        private static object MapPayload(IUdtMapper mapper, object payload, Type messageType)
        {
            // Encontra o método "Map" na interface IUdtMapper
            var mapMethodInfo = typeof(IUdtMapper).GetMethod(nameof(IUdtMapper.Map))!;

            // Cria uma referência ao método genérico específico para o nosso tipo de mensagem (ex: Map<ChamadaSenhaMessage>)
            var genericMapMethod = mapMethodInfo.MakeGenericMethod(messageType);

            // Invoca o método, passando a instância do mapper e o payload como argumento
            return genericMapMethod.Invoke(mapper, new[] { payload })!;
        }

        /// <summary>
        /// Registra automaticamente os tipos UDT Oracle de forma compatível com versões legadas.
        /// </summary>
        private void RegisterOracleUdtTypesLegacy()
        {
            try
            {
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();

                foreach (var assembly in assemblies)
                {
                    RegisterUdtTypesFromAssemblyLegacy(assembly);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao registrar tipos UDT Oracle automaticamente (modo legado).");
            }
        }

        /// <summary>
        /// Registra tipos UDT de um assembly específico usando abordagem compatível com Oracle 10g.
        /// </summary>
        /// <param name="assembly">O assembly a ser processado.</param>
        private void RegisterUdtTypesFromAssemblyLegacy(Assembly assembly)
        {
            try
            {
                var udtTypes = GetUdtTypesFromAssembly(assembly);

                foreach (var udtType in udtTypes)
                {
                    RegisterSingleUdtTypeLegacy(assembly, udtType);
                }
            }
            catch (ReflectionTypeLoadException ex)
            {
                _logger.LogDebug(ex, "Não foi possível carregar tipos do assembly '{AssemblyName}' (modo legado)", assembly.FullName);
            }
        }

        /// <summary>
        /// Obtém tipos UDT de um assembly.
        /// </summary>
        /// <param name="assembly">O assembly a ser processado.</param>
        /// <returns>Lista de tipos UDT encontrados.</returns>
        private static List<Type> GetUdtTypesFromAssembly(Assembly assembly)
        {
            return assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract &&
                       typeof(IOracleCustomType).IsAssignableFrom(t) &&
                       t.GetCustomAttribute<OracleCustomTypeMappingAttribute>() != null)
                .ToList();
        }

        /// <summary>
        /// Registra um único tipo UDT usando abordagem compatível com Oracle 10g.
        /// </summary>
        /// <param name="assembly">O assembly onde buscar a factory.</param>
        /// <param name="udtType">O tipo UDT a ser registrado.</param>
        private void RegisterSingleUdtTypeLegacy(Assembly assembly, Type udtType)
        {
            var mappingAttribute = udtType.GetCustomAttribute<OracleCustomTypeMappingAttribute>();
            if (mappingAttribute == null) return;

            var factoryType = FindFactoryType(assembly, udtType);

            if (factoryType != null)
            {
                try
                {
                    // Para Oracle 10g, usamos uma abordagem mais simples de registro
                    // Apenas força a criação das instâncias sem chamadas avançadas
                    _ = Activator.CreateInstance(udtType);
                    _ = Activator.CreateInstance(factoryType);

                    _logger.LogInformation("UDT Oracle '{UdtTypeName}' carregado com sucesso para o tipo '{UdtType}' usando factory '{FactoryType}' (modo legado).",
                        mappingAttribute.UdtTypeName, udtType.Name, factoryType.Name);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Falha ao carregar UDT '{UdtTypeName}' (modo legado). " +
                        "Continuando com fallback para Oracle 10g.",
                        mappingAttribute.UdtTypeName);
                }
            }
            else
            {
                _logger.LogWarning("Factory não encontrada para o UDT '{UdtTypeName}' (tipo: {UdtType}). " +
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
        private static Type? FindFactoryType(Assembly assembly, Type udtType)
        {
            return assembly.GetTypes()
                .FirstOrDefault(t => t.IsClass && !t.IsAbstract &&
                               typeof(IOracleCustomTypeFactory).IsAssignableFrom(t) &&
                               t.Name == $"{udtType.Name}Factory");
        }
    }
}
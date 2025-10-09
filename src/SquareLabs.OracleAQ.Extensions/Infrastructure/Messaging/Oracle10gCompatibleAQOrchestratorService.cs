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
    /// Serviço orquestrador compatível com Oracle 10g que estende o orquestrador padrão
    /// com funcionalidades específicas para contornar limitações de versões legadas do Oracle.
    /// </summary>
    /// <remarks>
    /// Inicializa uma nova instância da classe <see cref="Oracle10gCompatibleAQOrchestratorService"/>.
    /// </remarks>
    /// <param name="serviceProvider">O provedor de serviços.</param>
    /// <param name="logger">O logger para este serviço.</param>
    /// <param name="configuration">A configuração da aplicação.</param>
    /// <param name="listenerOptions">As opções de configuração do listener.</param>
    internal class Oracle10gCompatibleAQOrchestratorService(
        IServiceProvider serviceProvider,
        ILogger<Oracle10gCompatibleAQOrchestratorService> logger,
        IConfiguration configuration,
        OracleAQListenerOptions listenerOptions) : OracleAQOrchestratorService(serviceProvider, logger, configuration, listenerOptions)
    {
        private readonly ILogger<Oracle10gCompatibleAQOrchestratorService> _oracle10gLogger = logger;

        /// <summary>
        /// Executa o loop do listener para um listener específico usando abordagem compatível com Oracle 10g.
        /// </summary>
        /// <param name="listenerInfo">As informações do listener.</param>
        /// <param name="stoppingToken">Um token para monitorar solicitações de cancelamento.</param>
        /// <returns>Uma tarefa que representa a operação do loop do listener.</returns>
        protected override async Task RunListenerLoopAsync(ListenerInfo listenerInfo, CancellationToken stoppingToken)
        {
            _oracle10gLogger.LogInformation("Iniciando loop para o listener '{ListenerName}' na fila '{QueueName}' (modo compatível Oracle 10g).",
             listenerInfo.ListenerType.Name, listenerInfo.QueueName);

            if (!ListenerOptions.QueueToUdtMap.TryGetValue(listenerInfo.QueueName.ToUpper(), out var udtTypeNameForQueue))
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

                    Logger.LogInformation("Conexão estabelecida para a fila '{QueueName}'. Aguardando mensagens...", listenerInfo.QueueName);
                    _oracle10gLogger.LogDebug("Tipo UDT configurado: '{UdtTypeName}' para a fila '{QueueName}' (modo 10g)", udtTypeNameForQueue, listenerInfo.QueueName);

                    while (!stoppingToken.IsCancellationRequested && connection.State == System.Data.ConnectionState.Open)
                    {
                        try
                        {
                            // Primeira tentativa: abordagem simplificada sem especificar tipo UDT no construtor
                            var success = await TryProcessMessageSimplified(connection, listenerInfo, udtTypeNameForQueue, stoppingToken);

                            if (!success)
                            {
                                // Segunda tentativa: abordagem raw com DBMS_AQ diretamente
                                await ProcessMessageWithRawApproach(connection, listenerInfo, stoppingToken);
                            }
                        }
                        catch (OracleException oracleEx) when (oracleEx.Number == 6550 && oracleEx.Message.Contains("GET_TYPE_SHAPE"))
                        {
                            // Erro específico do Oracle 10g com GET_TYPE_SHAPE
                            _oracle10gLogger.LogWarning(oracleEx, "Detectado erro de incompatibilidade Oracle 10g. Tentando abordagem alternativa...");

                            // Tenta abordagem raw como fallback
                            await ProcessMessageWithRawApproach(connection, listenerInfo, stoppingToken);
                        }
                    }
                }
                catch (Exception exc)
                {
                    Logger.LogError(exc, "Ocorreram erros ao processar os eventos da fila '{QueueName}'", listenerInfo.QueueName);
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
            }
        }

        /// <summary>
        /// Tenta processar mensagem usando abordagem simplificada (criando queue sem especificar UDT no construtor).
        /// </summary>
        /// <param name="connection">Conexão Oracle.</param>
        /// <param name="listenerInfo">Informações do listener.</param>
        /// <param name="udtTypeName">Nome do tipo UDT.</param>
        /// <param name="stoppingToken">Token de cancelamento.</param>
        /// <returns>True se conseguiu processar, False caso contrário.</returns>
        private async Task<bool> TryProcessMessageSimplified(OracleConnection connection, ListenerInfo listenerInfo, string udtTypeName, CancellationToken stoppingToken)
        {
            try
            {
                using var tx = await connection.BeginTransactionAsync(stoppingToken);

                // Para Oracle 10g, tentamos criar a queue sem especificar o tipo UDT no construtor
                // para evitar o problema com GET_TYPE_SHAPE
                using var queue = new OracleAQQueue(listenerInfo.QueueName, connection);

                var dequeueOptions = new OracleAQDequeueOptions
                {
                    Wait = 10,
                    Visibility = OracleAQVisibilityMode.OnCommit,
                    DequeueMode = OracleAQDequeueMode.Remove,
                    NavigationMode = OracleAQNavigationMode.FirstMessage
                };

                _oracle10gLogger.LogDebug("Tentando fazer dequeue da fila '{QueueName}' (modo compatível 10g simplificado)...",
                    listenerInfo.QueueName);

                var message = queue.Dequeue(dequeueOptions);

                if (message?.Payload is not null)
                {
                    _oracle10gLogger.LogDebug("Mensagem recebida da fila '{QueueName}' via abordagem simplificada.", listenerInfo.QueueName);

                    await ProcessMessageInternal(message.Payload, listenerInfo, stoppingToken);
                    await tx.CommitAsync(stoppingToken);
                    return true;
                }
                else
                {
                    await tx.RollbackAsync(stoppingToken);
                    return true; // Não há mensagem, mas não é erro
                }
            }
            catch (Exception ex)
            {
                _oracle10gLogger.LogDebug(ex, "Abordagem simplificada falhou para fila '{QueueName}', tentando abordagem raw...", listenerInfo.QueueName);
                return false;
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
                _oracle10gLogger.LogDebug("Usando abordagem raw para Oracle 10g na fila '{QueueName}'", listenerInfo.QueueName);

                using var command = connection.CreateCommand();
                var udtTypeName = ListenerOptions.QueueToUdtMap[listenerInfo.QueueName.ToUpper()];

                command.CommandText = $@"
                    DECLARE
                        dequeue_options    DBMS_AQ.DEQUEUE_OPTIONS_T;
                        message_properties DBMS_AQ.MESSAGE_PROPERTIES_T;
                        message_handle     RAW(16);
                        message            {udtTypeName};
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
                    UdtTypeName = udtTypeName
                };
                command.Parameters.Add(payloadParam);

                using var tx = await connection.BeginTransactionAsync(stoppingToken);

                await command.ExecuteNonQueryAsync(stoppingToken);

                if (payloadParam.Value != null && payloadParam.Value != DBNull.Value)
                {
                    _oracle10gLogger.LogDebug("Mensagem obtida via abordagem raw da fila '{QueueName}'", listenerInfo.QueueName);

                    await ProcessMessageInternal(payloadParam.Value, listenerInfo, stoppingToken);
                    await tx.CommitAsync(stoppingToken);
                }
                else
                {
                    await tx.RollbackAsync(stoppingToken);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Erro na abordagem raw para fila '{QueueName}'", listenerInfo.QueueName);
                throw;
            }
        }

        /// <summary>
        /// Processa uma mensagem usando o pipeline padrão.
        /// </summary>
        /// <param name="payload">Payload da mensagem.</param>
        /// <param name="listenerInfo">Informações do listener.</param>
        /// <param name="stoppingToken">Token de cancelamento.</param>
        private async Task ProcessMessageInternal(object payload, ListenerInfo listenerInfo, CancellationToken stoppingToken)
        {
            try
            {
                // Debug detalhado para entender o problema de valores nulos
                _oracle10gLogger.LogDebug("=== DEBUG DETALHADO ORACLE 10G ===");
                _oracle10gLogger.LogDebug("Payload Type: {PayloadType}", payload?.GetType()?.FullName ?? "NULL");
                _oracle10gLogger.LogDebug("Payload ToString: {PayloadString}", payload?.ToString() ?? "NULL");
                _oracle10gLogger.LogDebug("Message Type: {MessageType}", listenerInfo.MessageType.FullName);

                if (payload != null)
                {
                    // Log de propriedades do payload
                    var properties = payload.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
                    _oracle10gLogger.LogDebug("Payload tem {PropertyCount} propriedades:", properties.Length);

                    foreach (var prop in properties)
                    {
                        try
                        {
                            var value = prop.GetValue(payload);
                            _oracle10gLogger.LogDebug("  - {PropertyName}: {PropertyValue} (Tipo: {PropertyType})",
                                prop.Name, value?.ToString() ?? "NULL", prop.PropertyType.Name);
                        }
                        catch (Exception propEx)
                        {
                            _oracle10gLogger.LogWarning(propEx, "Erro ao ler propriedade {PropertyName}", prop.Name);
                        }
                    }
                }

                using var messageScope = ServiceProvider.CreateScope();

                var listenerInstance = messageScope.ServiceProvider.GetRequiredService(listenerInfo.ListenerType);
                var mapper = messageScope.ServiceProvider.GetRequiredService<IUdtMapper>();

                _oracle10gLogger.LogDebug("Mapper Type: {MapperType}", mapper.GetType().FullName);

                object messageObject = MapPayload(mapper, payload, listenerInfo.MessageType);

                _oracle10gLogger.LogDebug("Message Object Type: {MessageObjectType}", messageObject?.GetType()?.FullName ?? "NULL");
                _oracle10gLogger.LogDebug("Message Object ToString: {MessageObjectString}", messageObject?.ToString() ?? "NULL");

                if (messageObject != null)
                {
                    // Log de propriedades do objeto mapeado
                    var mappedProperties = messageObject.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
                    _oracle10gLogger.LogDebug("Objeto mapeado tem {PropertyCount} propriedades:", mappedProperties.Length);

                    foreach (var prop in mappedProperties)
                    {
                        try
                        {
                            var value = prop.GetValue(messageObject);
                            _oracle10gLogger.LogDebug("  - {PropertyName}: {PropertyValue} (Tipo: {PropertyType})",
                                prop.Name, value?.ToString() ?? "NULL", prop.PropertyType.Name);
                        }
                        catch (Exception propEx)
                        {
                            _oracle10gLogger.LogWarning(propEx, "Erro ao ler propriedade mapeada {PropertyName}", prop.Name);
                        }
                    }
                }

                var handleMethod = listenerInfo.ListenerType.GetMethod(nameof(IOracleAQListener<object>.HandleMessageAsync))!;
                var task = (Task)handleMethod.Invoke(listenerInstance, new[] { messageObject, stoppingToken })!;
                await task;

                _oracle10gLogger.LogDebug("=== FIM DEBUG DETALHADO ===");
            }
            catch (Exception ex)
            {
                _oracle10gLogger.LogError(ex, "Erro durante processamento interno da mensagem Oracle 10g");
                throw;
            }
        }
    }
}
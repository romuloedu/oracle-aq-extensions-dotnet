using System.Reflection;
using System.Text.Json;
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
    /// Wrapper para dados JSON extraídos via abordagem raw do Oracle 10g.
    /// </summary>
    internal class JsonPayloadWrapper
    {
        public string? JsonData { get; set; }
    }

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
                            // Para Oracle 10g/11g, usa apenas a abordagem RAW que é mais confiável
                            _oracle10gLogger.LogDebug("Usando abordagem RAW diretamente para Oracle 10g/11g...");
                            await ProcessMessageWithRawApproach(connection, listenerInfo, stoppingToken);
                        }
                        catch (OracleException oracleEx) when (oracleEx.Number == 25228) // ORA-25228: timeout or end-of-fetch during message dequeue from queue
                        {
                            // Timeout normal do dequeue - apenas aguarda próxima iteração
                            _oracle10gLogger.LogDebug(oracleEx, "Timeout no dequeue - aguardando próxima mensagem...");
                        }
                        catch (OracleException oracleEx) when (oracleEx.Number == 6550 && oracleEx.Message.Contains("GET_TYPE_SHAPE"))
                        {
                            // Erro específico do Oracle 10g com GET_TYPE_SHAPE - já estamos usando RAW
                            _oracle10gLogger.LogError(oracleEx, "Erro GET_TYPE_SHAPE mesmo usando abordagem RAW. Verifique configuração UDT.");
                            throw;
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
        /// Processa mensagem usando abordagem raw para máxima compatibilidade com Oracle 10g.
        /// </summary>
        /// <param name="connection">Conexão Oracle.</param>
        /// <param name="listenerInfo">Informações do listener.</param>
        /// <param name="stoppingToken">Token de cancelamento.</param>
        private async Task ProcessMessageWithRawApproach(OracleConnection connection, ListenerInfo listenerInfo, CancellationToken stoppingToken)
        {
            try
            {
                _oracle10gLogger.LogDebug("Usando abordagem raw para Oracle 10g na fila '{QueueName}' (sem UDT)", listenerInfo.QueueName);

                using var command = connection.CreateCommand();
                var udtTypeName = ListenerOptions.QueueToUdtMap[listenerInfo.QueueName.ToUpper()];

                // Abordagem para Oracle 10g: extrai dados como JSON string para evitar GET_TYPE_SHAPE
                command.CommandText = $@"
                    DECLARE
                        dequeue_options    DBMS_AQ.DEQUEUE_OPTIONS_T;
                        message_properties DBMS_AQ.MESSAGE_PROPERTIES_T;
                        message_handle     RAW(16);
                        message            {udtTypeName};
                        json_payload       CLOB;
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
                        
                        -- Constrói JSON manualmente para evitar dependências de UDT
                        json_payload := '{{' ||
                            '""cdTriagemAtendimento"":' || NVL(TO_CHAR(message.CD_TRIAGEM_ATENDIMENTO), 'null') || ',' ||
                            '""senha"":' || CASE WHEN message.SENHA IS NOT NULL THEN '""' || message.SENHA || '""' ELSE 'null' END || ',' ||
                            '""filaId"":' || NVL(TO_CHAR(message.FILA_ID), 'null') || ',' ||
                            '""classificacaoNome"":' || CASE WHEN message.CLASSIFICACAO_NOME IS NOT NULL THEN '""' || message.CLASSIFICACAO_NOME || '""' ELSE 'null' END || ',' ||
                            '""status"":' || CASE WHEN message.STATUS IS NOT NULL THEN '""' || message.STATUS || '""' ELSE 'null' END || ',' ||
                            '""dataEvento"":' || CASE WHEN message.DATA_EVENTO IS NOT NULL THEN '""' || TO_CHAR(message.DATA_EVENTO, 'YYYY-MM-DD""T""HH24:MI:SS') || '""' ELSE 'null' END ||
                        '}}';
                        
                        :json_payload := json_payload;
                        
                    EXCEPTION
                        WHEN NO_DATA_FOUND THEN
                            :json_payload := NULL;
                    END;";

                var payloadParam = new OracleParameter("json_payload", OracleDbType.Clob)
                {
                    Direction = System.Data.ParameterDirection.Output
                };
                command.Parameters.Add(payloadParam);

                using var tx = await connection.BeginTransactionAsync(stoppingToken);

                await command.ExecuteNonQueryAsync(stoppingToken);

                if (payloadParam.Value != null && payloadParam.Value != DBNull.Value)
                {
                    var jsonString = payloadParam.Value.ToString();
                    _oracle10gLogger.LogDebug("JSON extraído via abordagem raw: {JsonString}", jsonString);

                    // Cria um objeto wrapper para simular o payload UDT
                    var jsonWrapper = new JsonPayloadWrapper { JsonData = jsonString };

                    await ProcessMessageInternal(jsonWrapper, listenerInfo, stoppingToken);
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

                // Para Oracle 10g, prioriza mapeamento JSON e manual sobre UDT padrão
                object messageObject = TryOracle10gSpecificMapping(mapper, payload, listenerInfo.MessageType);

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

        /// <summary>
        /// Tenta mapeamento específico para Oracle 10g, priorizando JSON e fallback manual.
        /// </summary>
        /// <param name="mapper">Mapper padrão.</param>
        /// <param name="payload">Payload Oracle.</param>
        /// <param name="messageType">Tipo de destino.</param>
        /// <returns>Objeto mapeado.</returns>
        private object TryOracle10gSpecificMapping(IUdtMapper mapper, object payload, Type messageType)
        {
            _oracle10gLogger.LogDebug("Iniciando mapeamento específico Oracle 10g...");

            // Abordagem 1: Verificar se o payload contém JSON (prioridade para Oracle 10g)
            try
            {
                var jsonResult = TryJsonMapping(payload, messageType);
                if (jsonResult != null && HasValidData(jsonResult))
                {
                    _oracle10gLogger.LogDebug("✅ Mapeamento JSON bem-sucedido para Oracle 10g");
                    return jsonResult;
                }
                _oracle10gLogger.LogDebug("Mapeamento JSON não aplicável, tentando abordagem manual...");
            }
            catch (Exception ex)
            {
                _oracle10gLogger.LogDebug(ex, "Mapeamento JSON falhou, tentando abordagem manual...");
            }

            // Abordagem 2: Mapeamento manual via reflection (específico para Oracle 10g)
            try
            {
                var manualResult = TryManualMapping(payload, messageType);
                if (manualResult != null && HasValidData(manualResult))
                {
                    _oracle10gLogger.LogDebug("✅ Mapeamento manual bem-sucedido para Oracle 10g");
                    return manualResult;
                }
                _oracle10gLogger.LogDebug("Mapeamento manual não retornou dados válidos, usando fallback...");
            }
            catch (Exception ex)
            {
                _oracle10gLogger.LogDebug(ex, "Mapeamento manual falhou, usando fallback...");
            }

            // Abordagem 3: Fallback para mapeamento padrão UDT
            try
            {
                var defaultResult = MapPayload(mapper, payload, messageType);
                _oracle10gLogger.LogDebug("Usando resultado do mapeamento UDT padrão como fallback");
                return defaultResult;
            }
            catch (Exception ex)
            {
                _oracle10gLogger.LogError(ex, "❌ Todas as abordagens de mapeamento falharam para Oracle 10g");
                throw;
            }
        }

        /// <summary>
        /// Tenta mapear o payload como JSON (para casos onde o Oracle 10g pode estar retornando JSON como string).
        /// Suporta JSON com e sem aspas nas chaves, incluindo JsonPayloadWrapper.
        /// </summary>
        /// <param name="payload">Payload Oracle.</param>
        /// <param name="messageType">Tipo de destino.</param>
        /// <returns>Objeto mapeado via JSON ou null.</returns>
        private object? TryJsonMapping(object payload, Type messageType)
        {
            string? jsonString = null;

            // Caso 1: JsonPayloadWrapper (usado no Oracle 10g raw approach)
            if (payload is JsonPayloadWrapper wrapper)
            {
                jsonString = wrapper.JsonData;
                _oracle10gLogger.LogDebug("Processando JsonPayloadWrapper com JSON: {JsonString}", jsonString);
            }
            else
            {
                // Caso 2: Busca por propriedades que podem conter JSON
                var payloadType = payload.GetType();
                var properties = payloadType.GetProperties(BindingFlags.Public | BindingFlags.Instance);

                foreach (var prop in properties)
                {
                    var value = prop.GetValue(payload);
                    if (value is string possibleJson && !string.IsNullOrWhiteSpace(possibleJson))
                    {
                        var trimmed = possibleJson.Trim();
                        if (trimmed.StartsWith('{') && trimmed.EndsWith('}'))
                        {
                            jsonString = trimmed;
                            _oracle10gLogger.LogDebug("Detectado JSON na propriedade '{PropertyName}': {JsonString}",
                                prop.Name, jsonString);
                            break;
                        }
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(jsonString))
            {
                return TryDeserializeWithMultipleOptions(jsonString, messageType);
            }

            return null;
        }/// <summary>
         /// Tenta deserializar JSON com múltiplas configurações para maximizar compatibilidade.
         /// </summary>
         /// <param name="jsonString">String JSON a deserializar.</param>
         /// <param name="messageType">Tipo de destino.</param>
         /// <returns>Objeto deserializado ou null.</returns>
        private object? TryDeserializeWithMultipleOptions(string jsonString, Type messageType)
        {
            // Configuração 1: Case insensitive com camelCase
            try
            {
                var options1 = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };

                var result = JsonSerializer.Deserialize(jsonString, messageType, options1);
                if (result != null)
                {
                    _oracle10gLogger.LogDebug("JSON deserializado com sucesso usando configuração camelCase");
                    return result;
                }
            }
            catch (Exception ex)
            {
                _oracle10gLogger.LogDebug(ex, "Falha na deserialização JSON com camelCase");
            }

            // Configuração 2: Case insensitive sem naming policy
            try
            {
                var options2 = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var result = JsonSerializer.Deserialize(jsonString, messageType, options2);
                if (result != null)
                {
                    _oracle10gLogger.LogDebug("JSON deserializado com sucesso usando configuração case insensitive");
                    return result;
                }
            }
            catch (Exception ex)
            {
                _oracle10gLogger.LogDebug(ex, "Falha na deserialização JSON case insensitive");
            }

            // Configuração 3: Configuração padrão
            try
            {
                var result = JsonSerializer.Deserialize(jsonString, messageType);
                if (result != null)
                {
                    _oracle10gLogger.LogDebug("JSON deserializado com sucesso usando configuração padrão");
                    return result;
                }
            }
            catch (Exception ex)
            {
                _oracle10gLogger.LogDebug(ex, "Falha na deserialização JSON com configuração padrão");
            }

            return null;
        }        /// <summary>
                 /// Mapeamento manual usando reflection com diferentes convenções de nomenclatura.
                 /// </summary>
                 /// <param name="payload">Payload Oracle.</param>
                 /// <param name="messageType">Tipo de destino.</param>
                 /// <returns>Objeto mapeado manualmente ou null.</returns>
        private object? TryManualMapping(object payload, Type messageType)
        {
            var result = Activator.CreateInstance(messageType);
            if (result == null) return null;

            var sourceType = payload.GetType();
            var sourceProperties = sourceType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            var targetProperties = messageType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanWrite)
                .ToList();

            _oracle10gLogger.LogDebug("Mapeamento manual: {SourceProps} propriedades origem → {TargetProps} propriedades destino",
                sourceProperties.Length, targetProperties.Count);

            foreach (var targetProp in targetProperties)
            {
                object? value = null;

                // Tentativa 1: Nome exato
                var sourceProp = sourceProperties.FirstOrDefault(p =>
                    string.Equals(p.Name, targetProp.Name, StringComparison.OrdinalIgnoreCase));

                if (sourceProp != null)
                {
                    value = sourceProp.GetValue(payload);
                    _oracle10gLogger.LogDebug("Mapeamento direto: {SourceProp} → {TargetProp} = {Value}",
                        sourceProp.Name, targetProp.Name, value?.ToString() ?? "NULL");
                }
                else
                {
                    // Tentativa 2: Conversões de nomenclatura comuns
                    var possibleNames = GeneratePossiblePropertyNames(targetProp.Name);

                    foreach (var possibleName in possibleNames)
                    {
                        sourceProp = sourceProperties.FirstOrDefault(p =>
                            string.Equals(p.Name, possibleName, StringComparison.OrdinalIgnoreCase));

                        if (sourceProp != null)
                        {
                            value = sourceProp.GetValue(payload);
                            _oracle10gLogger.LogDebug("Mapeamento por convenção: {SourceProp} → {TargetProp} = {Value}",
                                sourceProp.Name, targetProp.Name, value?.ToString() ?? "NULL");
                            break;
                        }
                    }
                }

                if (value != null)
                {
                    try
                    {
                        // Conversão de tipo se necessário
                        var convertedValue = ConvertValueIfNeeded(value, targetProp.PropertyType);
                        targetProp.SetValue(result, convertedValue);
                    }
                    catch (Exception ex)
                    {
                        _oracle10gLogger.LogWarning(ex, "Erro ao converter valor {Value} para propriedade {Property}",
                            value, targetProp.Name);
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Gera possíveis nomes de propriedades considerando diferentes convenções.
        /// </summary>
        /// <param name="targetPropertyName">Nome da propriedade destino.</param>
        /// <returns>Lista de possíveis nomes.</returns>
        private static List<string> GeneratePossiblePropertyNames(string targetPropertyName)
        {
            var names = new List<string>();

            // camelCase
            if (char.IsUpper(targetPropertyName[0]))
            {
                names.Add(char.ToLower(targetPropertyName[0]) + targetPropertyName[1..]);
            }

            // SNAKE_CASE
            var snakeCase = string.Concat(targetPropertyName.Select((x, i) =>
                i > 0 && char.IsUpper(x) ? "_" + x : x.ToString())).ToUpper();
            names.Add(snakeCase);

            // Original
            names.Add(targetPropertyName);

            return names;
        }

        /// <summary>
        /// Converte um valor para o tipo de destino se necessário.
        /// </summary>
        /// <param name="value">Valor origem.</param>
        /// <param name="targetType">Tipo destino.</param>
        /// <returns>Valor convertido.</returns>
        private static object? ConvertValueIfNeeded(object value, Type targetType)
        {
            if (value == null) return null;

            var sourceType = value.GetType();
            if (sourceType == targetType) return value;

            // Handle nullable types
            var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;

            if (underlyingType == typeof(DateTime) && value is string dateString)
            {
                if (DateTime.TryParse(dateString, out var dateValue))
                    return dateValue;
            }

            if (underlyingType == typeof(decimal) && value is string decimalString)
            {
                if (decimal.TryParse(decimalString, out var decimalValue))
                    return decimalValue;
            }

            try
            {
                return Convert.ChangeType(value, underlyingType);
            }
            catch
            {
                return value;
            }
        }

        /// <summary>
        /// Verifica se o objeto tem dados válidos (não são todos nulos).
        /// </summary>
        /// <param name="obj">Objeto a verificar.</param>
        /// <returns>True se tem dados válidos.</returns>
        private static bool HasValidData(object obj)
        {
            if (obj == null) return false;

            var properties = obj.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
            return properties.Any(prop => prop.GetValue(obj) != null);
        }
    }
}
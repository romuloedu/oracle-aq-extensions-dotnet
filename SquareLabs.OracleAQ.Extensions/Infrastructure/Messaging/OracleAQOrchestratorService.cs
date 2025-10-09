using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging
{
    /// <summary>
    /// Orchestrator service for managing Oracle AQ messaging operations.
    /// </summary>
    /// <remarks>
    /// Initializes a new instance of the <see cref="OracleAQOrchestratorService"/> class.
    /// </remarks>
    /// <param name="orchestrator">The Oracle AQ orchestrator instance.</param>
    internal class OracleAQOrchestratorService(IServiceProvider serviceProvider,
    ILogger<OracleAQOrchestratorService> logger,
    IConfiguration configuration,
    OracleAQListenerOptions listenerOptions) : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider = serviceProvider;
        private readonly ILogger<OracleAQOrchestratorService> _logger = logger;
        private readonly OracleAQListenerOptions _listenerOptions = listenerOptions;
        private readonly IConfiguration _configuration = configuration;
        private readonly List<ListenerInfo> _listeners = [];

        /// <summary>
        /// Executes the background service.
        /// </summary>
        /// <param name="stoppingToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task that represents the background service operation.</returns>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Orquestrador Oracle AQ iniciando.");

            using var scope = _serviceProvider.CreateScope();
            var listenerMarkers = scope.ServiceProvider.GetServices<IOracleAQListenerMarker>();

            foreach (var marker in listenerMarkers)
            {
                var listenerType = marker.GetType();
                var interfaceType = listenerType.GetInterfaces()
                .First(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IOracleAQListener<>));
                var messageType = interfaceType.GetGenericArguments()[0];
                var tempInstance = (dynamic)Activator.CreateInstance(listenerType)!;
                string queueName = tempInstance.QueueName;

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
        /// Runs the listener loop for a specific listener.
        /// Continuously listens for messages and processes them until cancellation is requested.
        /// </summary>
        /// <param name="info">The listener information.</param>
        /// <param name="stoppingToken">A token to monitor for cancellation requests.</param>
        /// <returns>A task that represents the listener loop operation.</returns>
        private async Task RunListenerLoopAsync(ListenerInfo listenerInfo, CancellationToken stoppingToken)
        {
            _logger.LogInformation("Iniciando loop para o listener '{ListenerName}' na fila '{QueueName}'.",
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
                    ?? throw new InvalidOperationException($"A string de conexão '{_listenerOptions.ConnectionStringName}' não foi encontrada no appsettings.json.");

                    using var connection = new OracleConnection(connectionString);
                    await connection.OpenAsync(stoppingToken);

                    var dequeueOptions = new OracleAQDequeueOptions
                    {
                        Wait = 10,
                        Visibility = OracleAQVisibilityMode.OnCommit,
                        DequeueMode = OracleAQDequeueMode.Remove,
                        NavigationMode = OracleAQNavigationMode.FirstMessage,
                    };

                    _logger.LogInformation("Conexão estabelecida para a fila '{QueueName}'. Aguardando mensagens...", listenerInfo.QueueName);

                    while (!stoppingToken.IsCancellationRequested && connection.State == System.Data.ConnectionState.Open)
                    {
                        using var tx = await connection.BeginTransactionAsync(stoppingToken);
                        using var queue = new OracleAQQueue(listenerInfo.QueueName, connection);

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
                }
                catch (Exception)
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
            }
        }

        private object MapPayload(IUdtMapper mapper, object payload, Type messageType)
        {
            // Encontra o método "Map" na interface IUdtMapper
            var mapMethodInfo = typeof(IUdtMapper).GetMethod(nameof(IUdtMapper.Map))!;

            // Cria uma referência ao método genérico específico para o nosso tipo de mensagem (ex: Map<ChamadaSenhaMessage>)
            var genericMapMethod = mapMethodInfo.MakeGenericMethod(messageType);

            // Invoca o método, passando a instância do mapper e o payload como argumento
            return genericMapMethod.Invoke(mapper, new[] { payload })!;
        }
    }

    /// <summary>
    /// Holds information about a listener, including its type, associated queue name, and message type.
    /// </summary>
    /// <param name="ListenerType">The type of the listener.</param>
    /// <param name="QueueName">The name of the associated queue.</param>
    /// <param name="MessageType">The type of the message being processed.</param>
    internal sealed record ListenerInfo(Type ListenerType, string QueueName, Type MessageType);

    /// <summary>
    /// Marker interface for Oracle AQ listener services.
    /// </summary>
    public interface IOracleAQListenerMarker { }
}
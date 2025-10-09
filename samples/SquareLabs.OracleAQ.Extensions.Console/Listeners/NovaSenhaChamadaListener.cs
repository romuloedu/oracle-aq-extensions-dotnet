using Microsoft.Extensions.Logging;
using SquareLabs.OracleAQ.Extensions.Console.DTOs;
using SquareLabs.OracleAQ.Extensions.Domain.Attributes;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging;

namespace SquareLabs.OracleAQ.Extensions.Console.Listeners
{
    [OracleAQListener("FILA_CHAMADA_SENHA")]
    public class NovaSenhaChamadaListener(ILogger<NovaSenhaChamadaListener> logger)
    : IOracleAQListener<ChamadaSenhaMessage>
    {
        private readonly ILogger<NovaSenhaChamadaListener> _logger = logger;

        // Lógica a ser executada para cada mensagem.
        public async Task HandleMessageAsync(ChamadaSenhaMessage message, CancellationToken cancellationToken)
        {
            _logger.LogInformation(">>> MENSAGEM RECEBIDA! Senha: {Senha}, Guichê: {Guiche}, ID: {ID}",
                message.NumeroSenha,
                message.Guiche,
                message.Id);

            await Task.CompletedTask;
        }
    }
}
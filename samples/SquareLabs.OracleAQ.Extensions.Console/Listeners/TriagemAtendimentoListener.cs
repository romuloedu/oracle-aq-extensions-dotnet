using Microsoft.Extensions.Logging;
using SquareLabs.OracleAQ.Extensions.Console.Models;
using SquareLabs.OracleAQ.Extensions.Domain.Attributes;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;

namespace SquareLabs.OracleAQ.Extensions.Console.Listeners
{
    [OracleAQListener("FILA_EVENTOS_TRIAGEM")]
    public class TriagemAtendimentoListener (ILogger<TriagemAtendimentoListener > logger)
    : IOracleAQListener<TriagemMessage>
    {
        private readonly ILogger<TriagemAtendimentoListener > _logger = logger;

        // Lógica a ser executada para cada mensagem.
        public async Task HandleMessageAsync(TriagemMessage message, CancellationToken cancellationToken)
        {
            // ATUALIZADO: Log com os novos campos da mensagem.
            _logger.LogInformation(
            ">>> NOVO EVENTO DE TRIAGEM! Senha: {Senha}, Fila: {Fila}, Status: {Status}, Classificação: {Classificacao}", 
            message.Senha, 
            message.FilaId,
            message.Status,
            message.ClassificacaoNome ?? "N/A");

            await Task.CompletedTask;
        }
    }
}
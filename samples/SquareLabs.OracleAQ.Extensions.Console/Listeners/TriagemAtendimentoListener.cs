using Microsoft.Extensions.Logging;
using SquareLabs.OracleAQ.Extensions.Console.Models;
using SquareLabs.OracleAQ.Extensions.Domain.Attributes;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;

namespace SquareLabs.OracleAQ.Extensions.Console.Listeners
{
    [OracleAQListener("FILA_EVENTOS_TRIAGEM")]
    public class TriagemAtendimentoListener(ILogger<TriagemAtendimentoListener> logger)
    : IOracleAQListener<TriagemMessage>
    {
        private readonly ILogger<TriagemAtendimentoListener> _logger = logger;

        // Lógica a ser executada para cada mensagem.
        public async Task HandleMessageAsync(TriagemMessage message, CancellationToken cancellationToken)
        {
            System.Console.WriteLine("=== MENSAGEM RECEBIDA (Oracle 10g Mode) ===");
            System.Console.WriteLine($"Message null: {message == null}");

            if (message != null)
            {
                System.Console.WriteLine($"CdTriagemAtendimento: {message.CdTriagemAtendimento?.ToString() ?? "NULL"}");
                System.Console.WriteLine($"Senha: {message.Senha ?? "NULL"}");
                System.Console.WriteLine($"FilaId: {message.FilaId?.ToString() ?? "NULL"}");
                System.Console.WriteLine($"ClassificacaoNome: {message.ClassificacaoNome ?? "NULL"}");
                System.Console.WriteLine($"Status: {message.Status ?? "NULL"}");
                System.Console.WriteLine($"DataEvento: {message.DataEvento?.ToString() ?? "NULL"}");

                // Verificar se algum valor foi preenchido
                bool hasData = message.CdTriagemAtendimento.HasValue ||
                              !string.IsNullOrEmpty(message.Senha) ||
                              message.FilaId.HasValue ||
                              !string.IsNullOrEmpty(message.ClassificacaoNome) ||
                              !string.IsNullOrEmpty(message.Status) ||
                              message.DataEvento.HasValue;

                System.Console.WriteLine($"Tem dados válidos: {hasData}");

                if (hasData)
                {
                    System.Console.WriteLine("✅ SUCESSO: Mensagem deserializada corretamente!");
                }
                else
                {
                    System.Console.WriteLine("❌ PROBLEMA: Todos os valores estão nulos!");
                }
            }

            System.Console.WriteLine("=============================================");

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
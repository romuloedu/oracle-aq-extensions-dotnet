using Microsoft.Extensions.Logging;
using SquareLabs.OracleAQ.Extensions.Console.Models;
using SquareLabs.OracleAQ.Extensions.Domain.Attributes;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;

namespace SquareLabs.OracleAQ.Extensions.Console.Listeners;

/// <summary>
/// Consome a fila <c>FILA_PEDIDOS</c>. Se <see cref="HandleMessageAsync"/> lançar uma exceção,
/// a mensagem volta para a fila.
/// </summary>
[OracleAQListener("FILA_PEDIDOS")]
public class PedidoListener(ILogger<PedidoListener> logger) : IOracleAQListener<PedidoMessage>
{
    public Task HandleMessageAsync(PedidoMessage message, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Pedido {Pedido} de {Cliente}: {Valor:C} ({Status})",
            message.CdPedido, message.Cliente, message.Valor, message.Status);

        return Task.CompletedTask;
    }
}

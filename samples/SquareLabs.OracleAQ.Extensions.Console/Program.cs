using Microsoft.Extensions.Hosting;
using SquareLabs.OracleAQ.Extensions.Domain.Enums;
using SquareLabs.OracleAQ.Extensions.Infrastructure;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddOracleAQListeners(options =>
{
    // Nome da connection string em appsettings.json (veja appsettings.template.json).
    options.ConnectionStringName = "OracleDb";

    // Versão do banco: Oracle10g, Oracle11g, Oracle12c, Oracle18c ou Oracle19c (padrão).
    options.CompatibilityLevel = OracleCompatibilityLevel.Oracle19c;

    // O tipo UDT de cada fila é descoberto no catálogo do banco. Se necessário, informe-o:
    // options.RegisterQueueUdt("FILA_PEDIDOS", "TIPO_PEDIDO");
});

await builder.Build().RunAsync();

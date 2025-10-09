using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SquareLabs.OracleAQ.Extensions.Infrastructure; // Namespace principal da sua biblioteca
using System.Reflection;

Console.WriteLine("Aplicação de Exemplo - Listener Oracle AQ");
Console.WriteLine("-----------------------------------------");

// Usa o Host Genérico para ter acesso a DI, Logging, e Configuração
var builder = Host.CreateDefaultBuilder(args);

// Configura os serviços da aplicação
builder.ConfigureServices((hostContext, services) =>
{
    // Adiciona e configura a sua biblioteca de listener
    services.AddOracleAQListeners(options =>
    {
        // 1. Informa qual o nome da connection string no appsettings.json
        // (Este passo é opcional se o nome for o padrão "OracleDb")
        options.ConnectionStringName = "OracleDb";

        // 2. Registra o mapeamento de UDT que esta aplicação precisa
        options.RegisterQueueUdt("FILA_EVENTOS_TRIAGEM", "TIPO_MENSAGEM_TRIAGEM");

        // 3. NOVO: Habilita modo de compatibilidade com Oracle 10g
        // Descomente a linha abaixo se estiver usando Oracle 10g
        options.UseOracle10gCompatibilityMode = true;

    }, Assembly.GetExecutingAssembly()); // Escaneia o assembly atual em busca de listeners
});

// Constrói e executa a aplicação
var host = builder.Build();
await host.RunAsync();

Console.WriteLine("Aplicação finalizada.");
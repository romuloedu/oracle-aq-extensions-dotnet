using Microsoft.Extensions.Hosting;
using SquareLabs.OracleAQ.Extensions.Infrastructure;

var builder = Host.CreateApplicationBuilder(args);

// Descobre os listeners deste assembly e os executa como Hosted Service.
builder.Services.AddOracleAQListeners(options =>
{
    // Nome da connection string em appsettings.json (veja appsettings.template.json).
    options.ConnectionStringName = "OracleDb";
});

await builder.Build().RunAsync();

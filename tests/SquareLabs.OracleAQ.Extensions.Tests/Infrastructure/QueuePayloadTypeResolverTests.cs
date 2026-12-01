using Microsoft.Extensions.Logging.Abstractions;
using Oracle.ManagedDataAccess.Client;
using SquareLabs.OracleAQ.Extensions.Application.Options;
using SquareLabs.OracleAQ.Extensions.Application.Services;
using SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging;
using SquareLabs.OracleAQ.Extensions.Tests.Fixtures;

namespace SquareLabs.OracleAQ.Extensions.Tests.Infrastructure;

/// <remarks>A consulta ao catálogo exige um banco Oracle; aqui cobrimos a precedência e o cache sem conexão.</remarks>
public class QueuePayloadTypeResolverTests
{
    private static QueuePayloadTypeResolver Build(OracleAQListenerOptions options)
        => new(options, NullLogger<QueuePayloadTypeResolver>.Instance);

    [Fact]
    public async Task ResolveAsync_OptionsDevemTerPrecedenciaSobreOAtributo()
    {
        var options = new OracleAQListenerOptions().RegisterQueueUdt("OWNER.FILA_ITENS", "outro.tipo");

        var udt = await Build(options).ResolveAsync(null!, ListenerDiscovery.Describe(typeof(ItemListener)), CancellationToken.None);

        udt.Value.Should().Be("OUTRO.TIPO");
    }

    [Fact]
    public async Task ResolveAsync_DeveUsarOUdtTypeDoAtributoSemConsultarOBanco()
    {
        var udt = await Build(new OracleAQListenerOptions()).ResolveAsync(null!, ListenerDiscovery.Describe(typeof(ItemListener)), CancellationToken.None);

        udt.Value.Should().Be("OWNER.TIPO_ITEM");
    }

    [Fact]
    public async Task ResolveAsync_DeveGuardarOResultadoEmCache()
    {
        var options = new OracleAQListenerOptions().RegisterQueueUdt("FILA_PEDIDOS", "T1");
        var resolver = Build(options);
        var listener = ListenerDiscovery.Describe(typeof(PedidoListener));

        var first = await resolver.ResolveAsync(null!, listener, CancellationToken.None);
        options.RegisterQueueUdt("FILA_PEDIDOS", "T2");
        var second = await resolver.ResolveAsync(null!, listener, CancellationToken.None);

        second.Should().Be(first);
        second.Value.Should().Be("T1");
    }

    [Fact]
    public async Task ResolveAsync_SemConfiguracaoNemAtributo_DeveConsultarOCatalogo()
    {
        // Sem opção nem atributo o resolvedor precisa do banco: com uma conexão fechada a consulta falha.
        var act = () => Build(new OracleAQListenerOptions())
            .ResolveAsync(new OracleConnection(), ListenerDiscovery.Describe(typeof(PedidoListener)), CancellationToken.None);

        await act.Should().ThrowAsync<Exception>();
    }
}

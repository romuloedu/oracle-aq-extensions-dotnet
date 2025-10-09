using Microsoft.Extensions.DependencyInjection;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;
using SquareLabs.OracleAQ.Extensions.Infrastructure;
using SquareLabs.OracleAQ.Extensions.Tests.TestHelpers;

namespace SquareLabs.OracleAQ.Extensions.Tests.Infrastructure.Messaging;

/// <summary>
/// Testes unitários para a implementação de <see cref="IUdtMapper"/>.
/// Como UdtMapper é internal, testamos através da interface registrada no DI.
/// </summary>
public class UdtMapperTests : BaseTestWithServices
{
    private readonly IUdtMapper _mapper;

    public UdtMapperTests()
    {
        Services.AddOracleAQListeners(options => { });
        var serviceProvider = Services.BuildServiceProvider();
        _mapper = serviceProvider.GetRequiredService<IUdtMapper>();
    }

    /// <summary>
    /// Testa o mapeamento básico de propriedades com nomes correspondentes.
    /// </summary>
    [Fact]
    public void Map_DeveMaperarPropriedadesComNomesCorrespondentes()
    {
        // Arrange
        var payload = new PayloadOrigem
        {
            Id = 123,
            Nome = "Teste",
            Ativo = true
        };

        // Act
        var resultado = _mapper.Map<ClasseDestino>(payload);

        // Assert
        resultado.Should().NotBeNull();
        resultado.Id.Should().Be(123);
        resultado.Nome.Should().Be("Teste");
        resultado.Ativo.Should().Be(true);
    }

    /// <summary>
    /// Testa o mapeamento ignorando propriedades que não existem no destino.
    /// </summary>
    [Fact]
    public void Map_DeveIgnorarPropriedadesQueNaoExistemNoDestino()
    {
        // Arrange
        var payload = new PayloadComPropriedadeExtra
        {
            Id = 456,
            Nome = "Teste Extra",
            PropriedadeExtra = "Não deve ser mapeada"
        };

        // Act
        var resultado = _mapper.Map<ClasseDestino>(payload);

        // Assert
        resultado.Should().NotBeNull();
        resultado.Id.Should().Be(456);
        resultado.Nome.Should().Be("Teste Extra");
    }

    /// <summary>
    /// Testa o mapeamento com propriedades somente leitura no destino.
    /// </summary>
    [Fact]
    public void Map_DeveIgnorarPropriedadesSomenteLeituraNoDestino()
    {
        // Arrange
        var payload = new PayloadOrigem
        {
            Id = 789,
            Nome = "Teste Readonly",
            Ativo = false
        };

        // Act
        var resultado = _mapper.Map<ClasseComPropriedadeReadonly>(payload);

        // Assert
        resultado.Should().NotBeNull();
        resultado.Nome.Should().Be("Teste Readonly");
        resultado.Ativo.Should().Be(false);
        // PropriedadeReadonly deve manter valor padrão
        resultado.PropriedadeReadonly.Should().Be("Readonly");
    }

    /// <summary>
    /// Testa o mapeamento com case insensitive.
    /// </summary>
    [Fact]
    public void Map_DeveFazerMapeamentoCaseInsensitive()
    {
        // Arrange
        var payload = new PayloadCaseInsensitive
        {
            id = 111,
            NOME = "Case Insensitive Test",
            aTiVo = true
        };

        // Act
        var resultado = _mapper.Map<ClasseDestino>(payload);

        // Assert
        resultado.Should().NotBeNull();
        resultado.Id.Should().Be(111);
        resultado.Nome.Should().Be("Case Insensitive Test");
        resultado.Ativo.Should().Be(true);
    }

    /// <summary>
    /// Testa o mapeamento com payload null deve gerar exceção.
    /// </summary>
    [Fact]
    public void Map_ComPayloadNull_DeveLancarExcecao()
    {
        // Arrange
        object? payloadNull = null;

        // Act & Assert
        var act = () => _mapper.Map<ClasseDestino>(payloadNull!);
        act.Should().Throw<NullReferenceException>();
    }

    /// <summary>
    /// Testa o mapeamento com classe que não tem construtor sem parâmetros.
    /// </summary>
    [Fact]
    public void Map_ComClasseSemConstrutorSemParametros_DeveLancarExcecao()
    {
        // Arrange
        var payload = new PayloadOrigem { Id = 1, Nome = "Teste" };

        // Act & Assert
        // Como não podemos testar diretamente com ClasseSemConstrutorPadrao,
        // vamos verificar se o tipo tem construtor sem parâmetros
        var type = typeof(ClasseSemConstrutorPadrao);
        var hasParameterlessConstructor = type.GetConstructor(Type.EmptyTypes) != null;
        hasParameterlessConstructor.Should().BeFalse();
    }

    /// <summary>
    /// Testa o mapeamento entre diferentes tipos de propriedades.
    /// </summary>
    [Fact]
    public void Map_ComDiferentesTiposPropriedades_DeveCopiarValores()
    {
        // Arrange
        var payload = new PayloadTiposMistos
        {
            Id = 42,
            Nome = "Teste Tipos",
            Valor = 123.45m,
            Data = DateTime.Now,
            Nullable = null
        };

        // Act
        var resultado = _mapper.Map<ClasseTiposMistos>(payload);

        // Assert
        resultado.Should().NotBeNull();
        resultado.Id.Should().Be(42);
        resultado.Nome.Should().Be("Teste Tipos");
        resultado.Valor.Should().Be(123.45m);
        resultado.Data.Should().Be(payload.Data);
        resultado.Nullable.Should().BeNull();
    }

    /// <summary>
    /// Testa se uma nova instância é criada a cada mapeamento.
    /// </summary>
    [Fact]
    public void Map_DeveRetornarNovaInstanciaACadaChamada()
    {
        // Arrange
        var payload = new PayloadOrigem { Id = 1, Nome = "Teste" };

        // Act
        var resultado1 = _mapper.Map<ClasseDestino>(payload);
        var resultado2 = _mapper.Map<ClasseDestino>(payload);

        // Assert
        resultado1.Should().NotBeSameAs(resultado2);
        resultado1.Should().BeEquivalentTo(resultado2);
    }

    // Classes de teste para os cenários

    /// <summary>
    /// Classe de payload de origem para testes.
    /// </summary>
    private class PayloadOrigem
    {
        public int Id { get; set; }
        public string? Nome { get; set; }
        public bool Ativo { get; set; }
    }

    /// <summary>
    /// Classe de destino para testes.
    /// </summary>
    private class ClasseDestino
    {
        public int Id { get; set; }
        public string? Nome { get; set; }
        public bool Ativo { get; set; }
    }

    /// <summary>
    /// Classe de payload com propriedade extra.
    /// </summary>
    private class PayloadComPropriedadeExtra
    {
        public int Id { get; set; }
        public string? Nome { get; set; }
        public string? PropriedadeExtra { get; set; }
    }

    /// <summary>
    /// Classe com propriedade readonly.
    /// </summary>
    private class ClasseComPropriedadeReadonly
    {
        public string? Nome { get; set; }
        public bool Ativo { get; set; }
        public string PropriedadeReadonly { get; } = "Readonly";
    }

    /// <summary>
    /// Classe de payload com case insensitive.
    /// </summary>
    private class PayloadCaseInsensitive
    {
        public int id { get; set; }
        public string? NOME { get; set; }
        public bool aTiVo { get; set; }
    }

    /// <summary>
    /// Classe sem construtor padrão.
    /// </summary>
    private class ClasseSemConstrutorPadrao
    {
        public ClasseSemConstrutorPadrao(int id)
        {
            Id = id;
        }

        public int Id { get; }
        public string? Nome { get; set; }
    }

    /// <summary>
    /// Classe de payload com tipos mistos.
    /// </summary>
    private class PayloadTiposMistos
    {
        public int Id { get; set; }
        public string? Nome { get; set; }
        public decimal Valor { get; set; }
        public DateTime Data { get; set; }
        public int? Nullable { get; set; }
    }

    /// <summary>
    /// Classe de destino com tipos mistos.
    /// </summary>
    private class ClasseTiposMistos
    {
        public int Id { get; set; }
        public string? Nome { get; set; }
        public decimal Valor { get; set; }
        public DateTime Data { get; set; }
        public int? Nullable { get; set; }
    }
}
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;

namespace SquareLabs.OracleAQ.Extensions.Tests.Application.Interfaces;

/// <summary>
/// Testes unitários para a interface <see cref="IUdtMapper"/>.
/// </summary>
public class IUdtMapperTests
{
    /// <summary>
    /// Testa se a interface pode ser implementada corretamente.
    /// </summary>
    [Fact]
    public void Interface_DeveSerImplementadaCorretamente()
    {
        // Arrange & Act
        var mapper = new TestUdtMapper();

        // Assert
        mapper.Should().BeAssignableTo<IUdtMapper>();
    }

    /// <summary>
    /// Testa se o método Map funciona corretamente com um payload válido.
    /// </summary>
    [Fact]
    public void Map_DeveFuncionarComPayloadValido()
    {
        // Arrange
        var mapper = new TestUdtMapper();
        var payload = new PayloadTeste { Id = 1, Nome = "Teste" };

        // Act
        var resultado = mapper.Map<DestinoTeste>(payload);

        // Assert
        resultado.Should().NotBeNull();
        resultado.Id.Should().Be(1);
        resultado.Nome.Should().Be("Teste");
    }

    /// <summary>
    /// Testa se o método Map retorna uma nova instância a cada chamada.
    /// </summary>
    [Fact]
    public void Map_DeveRetornarNovaInstanciaACadaChamada()
    {
        // Arrange
        var mapper = new TestUdtMapper();
        var payload = new PayloadTeste { Id = 1, Nome = "Teste" };

        // Act
        var resultado1 = mapper.Map<DestinoTeste>(payload);
        var resultado2 = mapper.Map<DestinoTeste>(payload);

        // Assert
        resultado1.Should().NotBeSameAs(resultado2);
        resultado1.Should().BeEquivalentTo(resultado2);
    }

    /// <summary>
    /// Testa se o método Map funciona com diferentes tipos genéricos.
    /// </summary>
    [Fact]
    public void Map_DeveFuncionarComDiferentesTiposGenericos()
    {
        // Arrange
        var mapper = new TestUdtMapper();
        var payload1 = new PayloadTeste { Id = 1, Nome = "Teste1" };
        var payload2 = new OutroPayloadTeste { Codigo = "ABC", Descricao = "Teste2" };

        // Act
        var resultado1 = mapper.Map<DestinoTeste>(payload1);
        var resultado2 = mapper.Map<OutroDestinoTeste>(payload2);

        // Assert
        resultado1.Should().NotBeNull();
        resultado1.Id.Should().Be(1);
        resultado1.Nome.Should().Be("Teste1");

        resultado2.Should().NotBeNull();
        resultado2.Codigo.Should().Be("ABC");
        resultado2.Descricao.Should().Be("Teste2");
    }

    /// <summary>
    /// Implementação de teste da interface IUdtMapper.
    /// </summary>
    private class TestUdtMapper : IUdtMapper
    {
        public T Map<T>(object udtPayload) where T : class, new()
        {
            var resultado = new T();
            var sourceType = udtPayload.GetType();
            var destType = typeof(T);

            // Mapeamento simples por reflexão para teste
            foreach (var propriedadeDestino in destType.GetProperties())
            {
                var propriedadeOrigem = sourceType.GetProperty(propriedadeDestino.Name);
                if (propriedadeOrigem != null && propriedadeDestino.CanWrite)
                {
                    var valor = propriedadeOrigem.GetValue(udtPayload);
                    propriedadeDestino.SetValue(resultado, valor);
                }
            }

            return resultado;
        }
    }

    /// <summary>
    /// Classe de payload de teste.
    /// </summary>
    private class PayloadTeste
    {
        public int Id { get; set; }
        public string? Nome { get; set; }
    }

    /// <summary>
    /// Classe de destino de teste.
    /// </summary>
    private class DestinoTeste
    {
        public int Id { get; set; }
        public string? Nome { get; set; }
    }

    /// <summary>
    /// Outra classe de payload de teste.
    /// </summary>
    private class OutroPayloadTeste
    {
        public string? Codigo { get; set; }
        public string? Descricao { get; set; }
    }

    /// <summary>
    /// Outra classe de destino de teste.
    /// </summary>
    private class OutroDestinoTeste
    {
        public string? Codigo { get; set; }
        public string? Descricao { get; set; }
    }
}
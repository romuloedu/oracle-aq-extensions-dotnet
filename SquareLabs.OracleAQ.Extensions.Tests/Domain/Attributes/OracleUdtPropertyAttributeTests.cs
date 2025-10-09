using SquareLabs.OracleAQ.Extensions.Domain.Attributes;
using System.Reflection;

namespace SquareLabs.OracleAQ.Extensions.Tests.Domain.Attributes;

/// <summary>
/// Testes unitários para a classe <see cref="OracleUdtPropertyAttribute"/>.
/// </summary>
public class OracleUdtPropertyAttributeTests
{
    /// <summary>
    /// Testa se o construtor define corretamente o valor da propriedade FieldName.
    /// </summary>
    [Fact]
    public void Constructor_DeveDeterFincarFieldNameCorretamente()
    {
        // Arrange
        const string fieldNameEsperado = "TESTE_CAMPO";

        // Act
        var attribute = new OracleUdtPropertyAttribute(fieldNameEsperado);

        // Assert
        attribute.FieldName.Should().Be(fieldNameEsperado);
    }

    /// <summary>
    /// Testa se o construtor funciona com string vazia.
    /// </summary>
    [Fact]
    public void Constructor_DeveFuncionarComStringVazia()
    {
        // Arrange
        const string fieldNameVazio = "";

        // Act
        var attribute = new OracleUdtPropertyAttribute(fieldNameVazio);

        // Assert
        attribute.FieldName.Should().Be(fieldNameVazio);
    }

    /// <summary>
    /// Testa se o construtor funciona com string null.
    /// </summary>
    [Fact]
    public void Constructor_DeveFuncionarComStringNull()
    {
        // Arrange
        const string? fieldNameNull = null;

        // Act
        var attribute = new OracleUdtPropertyAttribute(fieldNameNull!);

        // Assert
        attribute.FieldName.Should().BeNull();
    }

    /// <summary>
    /// Testa se o atributo pode ser aplicado a propriedades.
    /// </summary>
    [Fact]
    public void Attribute_DeveSerAplicavelAPropriedades()
    {
        // Arrange & Act
        var attributeUsage = typeof(OracleUdtPropertyAttribute)
            .GetCustomAttributes(typeof(AttributeUsageAttribute), false)
            .Cast<AttributeUsageAttribute>()
            .FirstOrDefault();

        // Assert
        attributeUsage.Should().NotBeNull();
        attributeUsage!.ValidOn.Should().HaveFlag(AttributeTargets.Property);
        attributeUsage.Inherited.Should().BeFalse();
        attributeUsage.AllowMultiple.Should().BeFalse();
    }

    /// <summary>
    /// Testa a aplicação do atributo em uma propriedade de teste.
    /// </summary>
    [Fact]
    public void Attribute_DeveSerAplicadoCorretamenteEmPropriedade()
    {
        // Arrange & Act
        var propriedade = typeof(ClasseTesteDomain).GetProperty(nameof(ClasseTesteDomain.PropriedadeTeste));
        var attribute = propriedade?.GetCustomAttribute<OracleUdtPropertyAttribute>();

        // Assert
        attribute.Should().NotBeNull();
        attribute!.FieldName.Should().Be("CAMPO_TESTE");
    }

    /// <summary>
    /// Classe de teste para verificar a aplicação do atributo.
    /// </summary>
    private class ClasseTesteDomain
    {
        [OracleUdtProperty("CAMPO_TESTE")]
        public string? PropriedadeTeste { get; set; }
    }
}
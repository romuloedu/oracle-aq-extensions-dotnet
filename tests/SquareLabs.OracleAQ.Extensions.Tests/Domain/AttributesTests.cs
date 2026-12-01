using SquareLabs.OracleAQ.Extensions.Domain.Attributes;

namespace SquareLabs.OracleAQ.Extensions.Tests.Domain;

public class AttributesTests
{
    [Fact]
    public void OracleAQListenerAttribute_DeveGuardarNomeDaFila()
        => new OracleAQListenerAttribute("FILA").QueueName.Should().Be("FILA");

    [Fact]
    public void OracleAQListenerAttribute_DeveSerRestritoAClasses()
    {
        var usage = (AttributeUsageAttribute)Attribute.GetCustomAttribute(typeof(OracleAQListenerAttribute), typeof(AttributeUsageAttribute))!;

        usage.ValidOn.Should().Be(AttributeTargets.Class);
        usage.AllowMultiple.Should().BeFalse();
    }

    [Fact]
    public void OracleUdtPropertyAttribute_DeveGuardarNomeDoCampoEServirApenasParaPropriedades()
    {
        new OracleUdtPropertyAttribute("CAMPO").FieldName.Should().Be("CAMPO");

        var usage = (AttributeUsageAttribute)Attribute.GetCustomAttribute(typeof(OracleUdtPropertyAttribute), typeof(AttributeUsageAttribute))!;
        usage.ValidOn.Should().Be(AttributeTargets.Property);
    }
}

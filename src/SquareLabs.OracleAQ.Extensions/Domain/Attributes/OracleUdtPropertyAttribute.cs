namespace SquareLabs.OracleAQ.Extensions.Domain.Attributes;

/// <summary>
/// Indica o nome do atributo/coluna Oracle (campo do UDT ou chave do JSON) que alimenta a propriedade decorada.
/// </summary>
/// <remarks>
/// Sem este atributo, o mapeamento é feito pelo nome da propriedade, ignorando maiúsculas/minúsculas
/// e separadores <c>_</c> (por exemplo, <c>CD_PEDIDO</c> corresponde a <c>CdPedido</c>).
/// </remarks>
/// <param name="fieldName">Nome do campo no Oracle.</param>
[AttributeUsage(AttributeTargets.Property, Inherited = false, AllowMultiple = false)]
public sealed class OracleUdtPropertyAttribute(string fieldName) : Attribute
{
    /// <summary>
    /// Obtém o nome do campo Oracle mapeado para a propriedade.
    /// </summary>
    public string FieldName { get; } = fieldName;
}

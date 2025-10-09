namespace SquareLabs.OracleAQ.Extensions.Domain.Attributes
{
    /// <summary>
    /// Inicializa uma nova instância da classe <see cref="OracleUdtPropertyAttribute"/>.
    /// </summary>
    /// <param name="fieldName">O nome da propriedade UDT.</param>
    [AttributeUsage(AttributeTargets.Property, Inherited = false, AllowMultiple = false)]
    public sealed class OracleUdtPropertyAttribute(string fieldName) : Attribute
    {
        /// <summary>
        /// Obtém ou define o nome da propriedade UDT.
        /// Esta propriedade é usada para mapear a propriedade UDT para um campo específico no banco de dados Oracle.
        /// </summary>
        public string FieldName { get; } = fieldName;
    }
}
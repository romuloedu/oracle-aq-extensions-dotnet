namespace SquareLabs.OracleAQ.Extensions.Domain.Attributes
{
    /// <summary>
    /// Initializes a new instance of the <see cref="OracleUdtPropertyAttribute"/> class.
    /// </summary>
    /// <param name="fieldName">The name of the UDT property.</param>
    [AttributeUsage(AttributeTargets.Property, Inherited = false, AllowMultiple = false)]
    public sealed class OracleUdtPropertyAttribute(string fieldName) : Attribute
    {
        /// <summary>
        /// Gets or sets the name of the UDT property.
        /// This property is used to map the UDT property to a specific field in the Oracle database.
        /// </summary>
        public string FieldName { get; } = fieldName;
    }
}
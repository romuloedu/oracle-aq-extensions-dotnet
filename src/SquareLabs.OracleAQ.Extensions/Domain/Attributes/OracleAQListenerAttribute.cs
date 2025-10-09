namespace SquareLabs.OracleAQ.Extensions.Domain.Attributes
{
    /// <summary>
    /// Decora uma classe de listener para especificar qual fila do Oracle AQ ela deve processar.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public sealed class OracleAQListenerAttribute : Attribute
    {
        /// <summary>
        /// O nome da Fila Oracle a ser ouvida.
        /// </summary>
        public string QueueName { get; }

        public OracleAQListenerAttribute(string queueName)
        {
            QueueName = queueName;
        }
    }
}
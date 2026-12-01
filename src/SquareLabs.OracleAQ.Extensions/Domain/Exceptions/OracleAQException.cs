namespace SquareLabs.OracleAQ.Extensions.Domain.Exceptions;

/// <summary>
/// Exceção base de todos os erros específicos desta biblioteca.
/// </summary>
public class OracleAQException : Exception
{
    /// <summary>Inicializa uma nova instância de <see cref="OracleAQException"/>.</summary>
    public OracleAQException()
    {
    }

    /// <summary>Inicializa uma nova instância de <see cref="OracleAQException"/> com uma mensagem.</summary>
    /// <param name="message">Descrição do erro.</param>
    public OracleAQException(string message) : base(message)
    {
    }

    /// <summary>Inicializa uma nova instância de <see cref="OracleAQException"/> com uma mensagem e a causa.</summary>
    /// <param name="message">Descrição do erro.</param>
    /// <param name="innerException">Exceção que originou o erro.</param>
    public OracleAQException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

/// <summary>
/// Erro de configuração: listener inválido, fila sem UDT registrado, opções inconsistentes etc.
/// </summary>
public sealed class OracleAQConfigurationException : OracleAQException
{
    /// <summary>Inicializa uma nova instância de <see cref="OracleAQConfigurationException"/>.</summary>
    public OracleAQConfigurationException()
    {
    }

    /// <summary>Inicializa uma nova instância de <see cref="OracleAQConfigurationException"/> com uma mensagem.</summary>
    /// <param name="message">Descrição do erro.</param>
    public OracleAQConfigurationException(string message) : base(message)
    {
    }

    /// <summary>Inicializa uma nova instância de <see cref="OracleAQConfigurationException"/> com uma mensagem e a causa.</summary>
    /// <param name="message">Descrição do erro.</param>
    /// <param name="innerException">Exceção que originou o erro.</param>
    public OracleAQConfigurationException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

/// <summary>
/// Falha ao converter o payload recebido da fila para o tipo de mensagem do listener.
/// </summary>
public sealed class MessageMappingException : OracleAQException
{
    /// <summary>Inicializa uma nova instância de <see cref="MessageMappingException"/>.</summary>
    public MessageMappingException()
    {
    }

    /// <summary>Inicializa uma nova instância de <see cref="MessageMappingException"/> com uma mensagem.</summary>
    /// <param name="message">Descrição do erro.</param>
    public MessageMappingException(string message) : base(message)
    {
    }

    /// <summary>Inicializa uma nova instância de <see cref="MessageMappingException"/> com uma mensagem e a causa.</summary>
    /// <param name="message">Descrição do erro.</param>
    /// <param name="innerException">Exceção que originou o erro.</param>
    public MessageMappingException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

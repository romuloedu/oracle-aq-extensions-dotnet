namespace SquareLabs.OracleAQ.Extensions.Application.Interfaces
{
    /// <summary>
    /// Interface para mapeamento de payloads Oracle UDT para objetos C#.
    /// Fornece um método para mapear um payload UDT para um tipo de classe especificado.
    /// </summary>
    public interface IUdtMapper
    {
        /// <summary>
        /// Mapeia o payload UDT fornecido para uma instância do tipo de classe especificado T.
        /// O tipo de classe T deve possuir um construtor sem parâmetros.
        /// </summary>
        /// <typeparam name="T">O tipo da classe para o qual mapear o payload UDT.</typeparam>
        /// <param name="udtPayload">O payload UDT a ser mapeado.</param>
        /// <returns>Uma instância do tipo de classe especificado T.</returns>
        T Map<T>(object udtPayload) where T : class, new();
    }
}
namespace SquareLabs.OracleAQ.Extensions.Application.Interfaces
{
    /// <summary>
    /// Interface for mapping Oracle UDT payloads to C# objects.
    /// Provides a method to map a UDT payload to a specified class type.
    /// </summary>
    public interface IUdtMapper
    {
        /// <summary>
        /// Maps the given UDT payload to an instance of the specified class type T.
        /// The class type T must have a parameterless constructor.
        /// </summary>
        /// <typeparam name="T">The type of the class to map the UDT payload to.</typeparam>
        /// <param name="udtPayload">The UDT payload to map.</param>
        /// <returns>An instance of the specified class type T.</returns>
        T Map<T>(object udtPayload) where T : class, new();
    }
}
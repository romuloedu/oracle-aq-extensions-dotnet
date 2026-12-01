using System.Reflection;

namespace SquareLabs.OracleAQ.Extensions.Application.Interfaces;

/// <summary>
/// Valida e prepara as classes UDT (<c>IOracleCustomType</c>) existentes nos assemblies da aplicação.
/// </summary>
public interface IUdtTypeRegistrar
{
    /// <summary>
    /// Verifica, para cada classe decorada com <c>OracleCustomTypeMapping</c>, se existe uma factory correspondente
    /// e se ambas podem ser instanciadas, registrando avisos quando houver problemas.
    /// </summary>
    /// <param name="assemblies">Assemblies a inspecionar.</param>
    void Register(IEnumerable<Assembly> assemblies);
}

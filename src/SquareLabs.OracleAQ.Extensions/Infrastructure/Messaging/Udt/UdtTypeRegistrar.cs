using System.Reflection;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Types;
using SquareLabs.OracleAQ.Extensions.Application.Interfaces;

namespace SquareLabs.OracleAQ.Extensions.Infrastructure.Messaging.Udt;

/// <summary>
/// Inspeciona os assemblies da aplicação em busca de classes UDT e valida a existência da factory de cada uma.
/// </summary>
/// <param name="logger">Logger do componente.</param>
internal sealed partial class UdtTypeRegistrar(ILogger<UdtTypeRegistrar> logger) : IUdtTypeRegistrar
{
    /// <inheritdoc />
    public void Register(IEnumerable<Assembly> assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);

        foreach (var assembly in assemblies.Distinct())
        {
            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                LogAssemblySkipped(assembly.FullName ?? "?", ex);
                continue;
            }

            foreach (var udtType in types.Where(IsUdtType))
            {
                RegisterUdt(types, udtType);
            }
        }
    }

    private static bool IsUdtType(Type type)
        => type is { IsClass: true, IsAbstract: false }
           && typeof(IOracleCustomType).IsAssignableFrom(type)
           && type.GetCustomAttribute<OracleCustomTypeMappingAttribute>() is not null;

    private void RegisterUdt(Type[] candidates, Type udtType)
    {
        var udtName = udtType.GetCustomAttribute<OracleCustomTypeMappingAttribute>()!.UdtTypeName;

        var factory = candidates.FirstOrDefault(t =>
            t is { IsClass: true, IsAbstract: false }
            && typeof(IOracleCustomTypeFactory).IsAssignableFrom(t)
            && (t.Name == $"{udtType.Name}Factory" || ReferenceEquals(t, udtType)));

        if (factory is null)
        {
            LogFactoryMissing(udtName, udtType.Name, $"{udtType.Name}Factory");
            return;
        }

        try
        {
            // Instanciar força o driver a conhecer o tipo e antecipa erros de construtor.
            _ = Activator.CreateInstance(udtType);
            _ = Activator.CreateInstance(factory);
            LogUdtLoaded(udtName, udtType.Name, factory.Name);
        }
        catch (Exception ex)
        {
            LogUdtFailed(udtName, ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Não foi possível carregar os tipos do assembly '{AssemblyName}'.")]
    private partial void LogAssemblySkipped(string assemblyName, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Factory não encontrada para o UDT '{UdtTypeName}' (tipo {UdtType}). Crie uma classe '{ExpectedFactory}' que implemente IOracleCustomTypeFactory.")]
    private partial void LogFactoryMissing(string udtTypeName, string udtType, string expectedFactory);

    [LoggerMessage(Level = LogLevel.Information, Message = "UDT Oracle '{UdtTypeName}' registrado para o tipo '{UdtType}' com a factory '{Factory}'.")]
    private partial void LogUdtLoaded(string udtTypeName, string udtType, string factory);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Falha ao carregar o UDT '{UdtTypeName}'. Verifique se a classe UDT e a factory possuem construtor público sem parâmetros.")]
    private partial void LogUdtFailed(string udtTypeName, Exception exception);
}

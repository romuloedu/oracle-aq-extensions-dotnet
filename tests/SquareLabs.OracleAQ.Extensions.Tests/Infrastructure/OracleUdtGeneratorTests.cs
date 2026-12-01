using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using SquareLabs.OracleAQ.Extensions.Generators;

namespace SquareLabs.OracleAQ.Extensions.Tests.Infrastructure;

/// <summary>Executa o gerador sobre código-fonte em memória e compila o resultado.</summary>
public class OracleUdtGeneratorTests
{
    private static readonly string[] Usings =
    [
        "using System;",
        "using SquareLabs.OracleAQ.Extensions.Domain.Attributes;",
    ];

    private static (ImmutableArray<Diagnostic> Generator, string[] Sources, ImmutableArray<Diagnostic> Compilation) Run(string code)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path))
            .ToArray();

        var compilation = CSharpCompilation.Create(
            "GeneratorInput",
            [CSharpSyntaxTree.ParseText(string.Join("\n", Usings) + "\n" + code)],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var driver = CSharpGeneratorDriver.Create(new OracleUdtGenerator()).RunGeneratorsAndUpdateCompilation(compilation, out var output, out var generatorDiagnostics);
        var sources = driver.GetRunResult().GeneratedTrees.Select(t => t.ToString()).ToArray();

        return (generatorDiagnostics, sources, output.GetDiagnostics());
    }

    [Fact]
    public void DeveGerarClasseQueCompilaSemErros()
    {
        var (generator, sources, compilation) = Run("""
            namespace Demo.Mensagens
            {
                [OracleUdt("VENDAS.TIPO_PEDIDO")]
                public class Pedido
                {
                    public int CdPedido { get; set; }
                    public string? Cliente { get; set; }
                    public decimal Valor { get; init; }
                    [OracleUdtProperty("DT_CRIACAO")] public DateTime Criado { get; set; }
                }
            }
            """);

        generator.Should().BeEmpty();
        compilation.Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var source = sources.Should().ContainSingle().Subject;
        source.Should().Contain("namespace Demo.Mensagens")
            .And.Contain("public sealed class PedidoUdt")
            .And.Contain("OracleCustomTypeMapping(\"VENDAS.TIPO_PEDIDO\")")
            .And.Contain("OracleObjectMapping(\"CD_PEDIDO\")")
            .And.Contain("OracleObjectMapping(\"DT_CRIACAO\")")
            .And.Contain("IOracleUdtPayload");
    }

    [Fact]
    public void DeveGerarClasseInternaParaMensagemInternaEEmNamespaceGlobal()
    {
        var (_, sources, compilation) = Run("""
            [OracleUdt("TIPO_X")]
            internal class Interna { public string? A { get; set; } }
            """);

        compilation.Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        sources.Single().Should().Contain("internal sealed class InternaUdt").And.NotContain("namespace ");
    }

    [Fact]
    public void DeveIgnorarPropriedadesSemSetterPublicoEstaticasEIndexadoresEAvisarTiposNaoSuportados()
    {
        var (generator, sources, compilation) = Run("""
            [OracleUdt("TIPO_X")]
            public class Msg
            {
                public string? Ok { get; set; }
                public string? SoLeitura { get; }
                public string? SetterPrivado { get; private set; }
                public static string? Estatica { get; set; }
                public System.Collections.Generic.List<int>? Lista { get; set; }
            }
            """);

        var warning = generator.Should().ContainSingle().Subject;
        warning.Id.Should().Be("OAQ001");
        warning.Severity.Should().Be(DiagnosticSeverity.Warning);
        warning.GetMessage().Should().Contain("Lista");

        var source = sources.Single();
        source.Should().Contain("public string? Ok").And.NotContain("SoLeitura").And.NotContain("SetterPrivado")
            .And.NotContain("Estatica").And.NotContain("Lista");
        compilation.Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
    }

    [Fact]
    public void DeveIncluirPropriedadesHerdadas()
    {
        var (_, sources, _) = Run("""
            public class Base { public int Id { get; set; } }
            [OracleUdt("TIPO_X")]
            public class Filha : Base { public string? Nome { get; set; } }
            """);

        sources.Single().Should().Contain("OracleObjectMapping(\"ID\")").And.Contain("OracleObjectMapping(\"NOME\")");
    }

    [Theory]
    [InlineData("tipo; drop", "OAQ002")]
    [InlineData("1TIPO", "OAQ002")]
    public void DeveRejeitarNomeDeTipoInvalido(string name, string id)
    {
        var (generator, sources, _) = Run($$"""
            [OracleUdt("{{name}}")]
            public class Msg { public string? A { get; set; } }
            """);

        generator.Should().ContainSingle().Which.Id.Should().Be(id);
        sources.Should().BeEmpty();
    }

    [Theory]
    [InlineData("public abstract class Msg { public string? A { get; set; } }")]
    [InlineData("public static class Msg { }")]
    [InlineData("public class Msg<T> { public string? A { get; set; } }")]
    public void DeveRejeitarClassesInvalidas(string declaration)
    {
        var (generator, sources, _) = Run($"[OracleUdt(\"TIPO_X\")]\n{declaration}");

        generator.Should().Contain(d => d.Id == "OAQ003");
        sources.Should().BeEmpty();
    }

    [Fact]
    public void DeveRejeitarClasseAninhada()
    {
        var (generator, sources, _) = Run("""
            public class Externa
            {
                [OracleUdt("TIPO_X")]
                public class Msg { public string? A { get; set; } }
            }
            """);

        generator.Should().Contain(d => d.Id == "OAQ003");
        sources.Should().BeEmpty();
    }

    [Fact]
    public void DeveExigirConstrutorSemParametros()
    {
        var (generator, sources, _) = Run("""
            [OracleUdt("TIPO_X")]
            public class Msg
            {
                public Msg(int valor) { }
                public string? A { get; set; }
            }
            """);

        generator.Should().ContainSingle().Which.Id.Should().Be("OAQ004");
        sources.Should().BeEmpty();
    }

    [Fact]
    public void NaoDeveGerarNadaParaClassesSemOAtributo()
    {
        var (generator, sources, _) = Run("public class Msg { public string? A { get; set; } }");

        generator.Should().BeEmpty();
        sources.Should().BeEmpty();
    }
}

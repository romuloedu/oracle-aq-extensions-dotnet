using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace SquareLabs.OracleAQ.Extensions.Generators;

/// <summary>
/// Gera, para cada mensagem decorada com <c>[OracleUdt("SCHEMA.TIPO")]</c>, a classe do driver ODP.NET
/// (<c>IOracleCustomType</c> + <c>IOracleCustomTypeFactory</c> + <c>[OracleCustomTypeMapping]</c>) e a conversão
/// tipada para a mensagem, sem reflexão em tempo de execução.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class OracleUdtGenerator : IIncrementalGenerator
{
    private const string UdtAttribute = "SquareLabs.OracleAQ.Extensions.Domain.Attributes.OracleUdtAttribute";
    private const string PropertyAttribute = "SquareLabs.OracleAQ.Extensions.Domain.Attributes.OracleUdtPropertyAttribute";
    private const string PayloadInterface = "global::SquareLabs.OracleAQ.Extensions.Domain.Interfaces.IOracleUdtPayload";

    private static readonly Regex UdtNamePattern = new(@"^[A-Za-z][A-Za-z0-9_$#]*(\.[A-Za-z][A-Za-z0-9_$#]*)?$", RegexOptions.CultureInvariant);

    private static readonly DiagnosticDescriptor UnsupportedProperty = new(
        "OAQ001", "Tipo de propriedade não suportado",
        "A propriedade '{0}' do tipo '{1}' não é suportada pelo [OracleUdt] e será ignorada (use string, numéricos, bool, enum, DateTime ou DateTimeOffset)",
        "SquareLabs.OracleAQ", DiagnosticSeverity.Warning, isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor InvalidUdtName = new(
        "OAQ002", "Nome de tipo Oracle inválido",
        "'{0}' não é um identificador Oracle válido (use TIPO ou SCHEMA.TIPO)",
        "SquareLabs.OracleAQ", DiagnosticSeverity.Error, isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor InvalidMessageClass = new(
        "OAQ003", "Classe de mensagem inválida",
        "A classe '{0}' decorada com [OracleUdt] deve ser uma classe de nível superior, não abstrata, não estática e não genérica",
        "SquareLabs.OracleAQ", DiagnosticSeverity.Error, isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor MissingConstructor = new(
        "OAQ004", "Construtor ausente",
        "A classe '{0}' precisa de um construtor sem parâmetros acessível (public ou internal)",
        "SquareLabs.OracleAQ", DiagnosticSeverity.Error, isEnabledByDefault: true);

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var results = context.SyntaxProvider.ForAttributeWithMetadataName(
            UdtAttribute,
            static (node, _) => node is ClassDeclarationSyntax,
            static (ctx, ct) => Analyze(ctx, ct));

        context.RegisterSourceOutput(results, static (spc, result) =>
        {
            foreach (var diagnostic in result.Diagnostics)
            {
                spc.ReportDiagnostic(diagnostic.ToDiagnostic());
            }

            if (result.Source is not null)
            {
                spc.AddSource(result.HintName, SourceText.From(result.Source, Encoding.UTF8));
            }
        });
    }

    private static GenerationResult Analyze(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        var symbol = (INamedTypeSymbol)context.TargetSymbol;
        var location = LocationInfo.From(symbol.Locations.FirstOrDefault());
        var diagnostics = new List<DiagnosticInfo>();

        var udtName = context.Attributes[0].ConstructorArguments.FirstOrDefault().Value as string;
        if (udtName is null || !UdtNamePattern.IsMatch(udtName))
        {
            diagnostics.Add(new DiagnosticInfo(InvalidUdtName, location, udtName ?? string.Empty));
        }

        if (symbol.ContainingType is not null || symbol.IsAbstract || symbol.IsStatic || symbol.IsGenericType)
        {
            diagnostics.Add(new DiagnosticInfo(InvalidMessageClass, location, symbol.Name));
        }

        if (!symbol.InstanceConstructors.Any(c => c.Parameters.Length == 0 &&
                c.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal))
        {
            diagnostics.Add(new DiagnosticInfo(MissingConstructor, location, symbol.Name));
        }

        if (diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error))
        {
            return new GenerationResult(string.Empty, null, diagnostics.ToArray());
        }

        var members = new List<Member>();
        foreach (var property in GetMappableProperties(symbol))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var kind = Classify(property.Type, out var isNullable);
            if (kind == Kind.Unsupported)
            {
                diagnostics.Add(new DiagnosticInfo(
                    UnsupportedProperty, LocationInfo.From(property.Locations.FirstOrDefault()), property.Name, property.Type.ToDisplayString()));
                continue;
            }

            members.Add(new Member(
                property.Name,
                ResolveFieldName(property),
                kind,
                isNullable,
                property.Type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)));
        }

        var source = Emit(symbol, udtName!, members);
        return new GenerationResult(symbol.ToDisplayString() + ".OracleUdt.g.cs", source, diagnostics.ToArray());
    }

    private static IEnumerable<IPropertySymbol> GetMappableProperties(INamedTypeSymbol symbol)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (INamedTypeSymbol? type = symbol; type is not null && type.SpecialType != SpecialType.System_Object; type = type.BaseType)
        {
            foreach (var property in type.GetMembers().OfType<IPropertySymbol>())
            {
                if (property.IsStatic || property.IsIndexer || property.IsOverride
                    || property.DeclaredAccessibility != Accessibility.Public
                    || property.SetMethod is null
                    || property.SetMethod.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal)
                    || !seen.Add(property.Name))
                {
                    continue;
                }

                yield return property;
            }
        }
    }

    private static string ResolveFieldName(IPropertySymbol property)
    {
        var attribute = property.GetAttributes()
            .FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == PropertyAttribute);

        return attribute?.ConstructorArguments.FirstOrDefault().Value is string name && name.Length > 0
            ? name
            : ToOracleName(property.Name);
    }

    /// <summary>Converte <c>CdPedido</c> em <c>CD_PEDIDO</c> (e <c>XMLParser</c> em <c>XML_PARSER</c>).</summary>
    internal static string ToOracleName(string propertyName)
    {
        var builder = new StringBuilder(propertyName.Length + 4);
        for (var i = 0; i < propertyName.Length; i++)
        {
            var c = propertyName[i];
            if (i > 0 && char.IsUpper(c) &&
                (char.IsLower(propertyName[i - 1]) || char.IsDigit(propertyName[i - 1]) ||
                 (char.IsUpper(propertyName[i - 1]) && i + 1 < propertyName.Length && char.IsLower(propertyName[i + 1]))))
            {
                builder.Append('_');
            }

            builder.Append(char.ToUpperInvariant(c));
        }

        return builder.ToString();
    }

    private static Kind Classify(ITypeSymbol type, out bool isNullable)
    {
        // Referência só é "não anulável" quando o contexto nullable da mensagem a declara assim (string vs string?).
        isNullable = type.IsReferenceType && type.NullableAnnotation != NullableAnnotation.NotAnnotated;
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
        {
            isNullable = true;
            type = nullable.TypeArguments[0];
        }

        if (type.TypeKind == TypeKind.Enum)
        {
            return Kind.Enum;
        }

        switch (type.SpecialType)
        {
            case SpecialType.System_String:
                return Kind.Text;
            case SpecialType.System_Boolean:
                return Kind.Bool;
            case SpecialType.System_Byte:
            case SpecialType.System_SByte:
            case SpecialType.System_Int16:
            case SpecialType.System_UInt16:
            case SpecialType.System_Int32:
            case SpecialType.System_UInt32:
            case SpecialType.System_Int64:
            case SpecialType.System_UInt64:
            case SpecialType.System_Single:
            case SpecialType.System_Double:
            case SpecialType.System_Decimal:
                return Kind.Number;
            case SpecialType.System_DateTime:
                return Kind.DateTime;
        }

        return type.ToDisplayString() == "System.DateTimeOffset" ? Kind.DateTimeOffset : Kind.Unsupported;
    }

    private static string Emit(INamedTypeSymbol message, string udtName, List<Member> members)
    {
        var messageType = message.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var ns = message.ContainingNamespace.IsGlobalNamespace ? null : message.ContainingNamespace.ToDisplayString();
        var visibility = message.DeclaredAccessibility == Accessibility.Public ? "public" : "internal";
        var className = message.Name + "Udt";
        var indent = ns is null ? string.Empty : "    ";

        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated>");
        sb.AppendLine("//     Gerado por SquareLabs.OracleAQ.Extensions.Generators. Não edite este arquivo.");
        sb.AppendLine("// </auto-generated>");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();
        if (ns is not null)
        {
            sb.AppendLine($"namespace {ns}");
            sb.AppendLine("{");
        }

        void Line(string text) => sb.AppendLine(text.Length == 0 ? text : indent + text);

        Line("/// <summary>");
        Line($"/// Classe do driver ODP.NET para o tipo Oracle <c>{udtName}</c>, gerada a partir de <see cref=\"{messageType.Replace("global::", string.Empty)}\"/>.");
        Line("/// </summary>");
        Line($"[global::Oracle.ManagedDataAccess.Types.OracleCustomTypeMapping({Literal(udtName)})]");
        Line($"{visibility} sealed class {className} :");
        Line("    global::Oracle.ManagedDataAccess.Types.IOracleCustomType,");
        Line("    global::Oracle.ManagedDataAccess.Types.IOracleCustomTypeFactory,");
        Line($"    {PayloadInterface}");
        Line("{");

        foreach (var member in members)
        {
            Line($"    [global::Oracle.ManagedDataAccess.Types.OracleObjectMapping({Literal(member.Field)})]");
            Line($"    public {StorageType(member.Kind)} {member.Name} {{ get; set; }}");
            Line(string.Empty);
        }

        Line("    /// <inheritdoc />");
        Line("    public global::Oracle.ManagedDataAccess.Types.IOracleCustomType CreateObject() => new " + className + "();");
        Line(string.Empty);
        Line("    /// <inheritdoc />");
        Line("    public void ToCustomObject(global::Oracle.ManagedDataAccess.Client.OracleConnection con, object udt)");
        Line("    {");
        foreach (var member in members)
        {
            Line($"        {member.Name} = ({StorageType(member.Kind)})global::Oracle.ManagedDataAccess.Types.OracleUdt.GetValue(con, udt, {Literal(member.Field)});");
        }

        Line("    }");
        Line(string.Empty);
        Line("    /// <inheritdoc />");
        Line("    public void FromCustomObject(global::Oracle.ManagedDataAccess.Client.OracleConnection con, object udt)");
        Line("    {");
        foreach (var member in members)
        {
            Line($"        global::Oracle.ManagedDataAccess.Types.OracleUdt.SetValue(con, udt, {Literal(member.Field)}, {member.Name});");
        }

        Line("    }");
        Line(string.Empty);
        Line("    /// <inheritdoc />");
        Line("    public object ToMessage() => new " + messageType);
        Line("    {");
        foreach (var member in members)
        {
            Line($"        {member.Name} = {Convert(member)},");
        }

        Line("    };");
        Line("}");

        if (ns is not null)
        {
            sb.AppendLine("}");
        }

        return sb.ToString();
    }

    private static string StorageType(Kind kind) => kind switch
    {
        Kind.Text => "string?",
        Kind.DateTime or Kind.DateTimeOffset => "global::System.DateTime?",
        _ => "decimal?",
    };

    /// <summary>Expressão que converte o valor armazenado no UDT para o tipo da propriedade da mensagem.</summary>
    private static string Convert(Member m)
    {
        var name = m.Name;
        var type = m.TypeName;
        var underlying = m.IsNullable && m.Kind != Kind.Text ? type.TrimEnd('?') : type;

        return m.Kind switch
        {
            Kind.Text => m.IsNullable ? name : $"{name} ?? string.Empty",
            Kind.Number or Kind.Enum => m.IsNullable
                ? $"{name} is null ? ({underlying}?)null : ({underlying}){name}.Value"
                : $"({underlying})({name} ?? 0m)",
            Kind.Bool => m.IsNullable
                ? $"{name} is null ? (bool?)null : {name}.Value != 0m"
                : $"({name} ?? 0m) != 0m",
            Kind.DateTime => m.IsNullable ? name : $"{name} ?? default",
            Kind.DateTimeOffset => m.IsNullable
                ? $"{name} is null ? (global::System.DateTimeOffset?)null : new global::System.DateTimeOffset({name}.Value)"
                : $"{name} is null ? default : new global::System.DateTimeOffset({name}.Value)",
            _ => "default",
        };
    }

    private static string Literal(string value) => SymbolDisplay.FormatLiteral(value, quote: true);

    private enum Kind { Unsupported, Text, Number, Bool, Enum, DateTime, DateTimeOffset }

    private sealed record Member(string Name, string Field, Kind Kind, bool IsNullable, string TypeName);

    private sealed record LocationInfo(string Path, TextSpan Span, LinePositionSpan LineSpan)
    {
        public static LocationInfo? From(Location? location)
            => location is { IsInSource: true }
                ? new LocationInfo(location.SourceTree!.FilePath, location.SourceSpan, location.GetLineSpan().Span)
                : null;

        public Location ToLocation() => Location.Create(Path, Span, LineSpan);
    }

    private sealed record DiagnosticInfo(DiagnosticDescriptor Descriptor, LocationInfo? Location, params string[] Args)
    {
        public DiagnosticSeverity Severity => Descriptor.DefaultSeverity;

        public Diagnostic ToDiagnostic() => Diagnostic.Create(Descriptor, Location?.ToLocation(), Args.Cast<object>().ToArray());

        public bool Equals(DiagnosticInfo? other)
            => other is not null && Descriptor == other.Descriptor && Equals(Location, other.Location) && Args.SequenceEqual(other.Args);

        public override int GetHashCode() => Descriptor.Id.GetHashCode() ^ Args.Length;
    }

    private sealed record GenerationResult(string HintName, string? Source, DiagnosticInfo[] Diagnostics)
    {
        public bool Equals(GenerationResult? other)
            => other is not null && HintName == other.HintName && Source == other.Source && Diagnostics.SequenceEqual(other.Diagnostics);

        public override int GetHashCode() => (HintName, Source).GetHashCode();
    }
}

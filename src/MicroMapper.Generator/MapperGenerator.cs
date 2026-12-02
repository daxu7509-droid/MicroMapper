using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace MicroMapper.Generator;

[Generator(LanguageNames.CSharp)]
public sealed class MapperGenerator : IIncrementalGenerator
{
    private const string MapperAttributeName = "MicroMapper.MapperAttribute";
    private const string MapPropertyAttributeName = "MicroMapper.MapPropertyAttribute";
    private const string MapIgnoreAttributeName = "MicroMapper.MapIgnoreAttribute";

    private static readonly DiagnosticDescriptor InvalidMethod = new(
        "MM001", "Invalid mapping method", "Mapping method '{0}' must be a static partial method with one non-ref parameter and a non-void return type",
        "MicroMapper", DiagnosticSeverity.Error, true);
    private static readonly DiagnosticDescriptor Construction = new(
        "MM002", "Destination cannot be constructed", "Destination type '{0}' must have exactly one public constructor whose parameters match readable source properties",
        "MicroMapper", DiagnosticSeverity.Error, true);
    private static readonly DiagnosticDescriptor Unmapped = new(
        "MM003", "Destination property is not mapped", "Writable destination property '{0}' is not mapped; add a source rule or MapIgnore",
        "MicroMapper", DiagnosticSeverity.Error, true);
    private static readonly DiagnosticDescriptor Incompatible = new(
        "MM004", "Member types are incompatible", "Source member '{0}' cannot be implicitly converted to destination member '{1}'",
        "MicroMapper", DiagnosticSeverity.Error, true);
    private static readonly DiagnosticDescriptor Nullable = new(
        "MM005", "Nullable source cannot map to non-null destination", "Nullable source member '{0}' cannot be assigned to non-nullable destination member '{1}'",
        "MicroMapper", DiagnosticSeverity.Error, true);
    private static readonly DiagnosticDescriptor InvalidRule = new(
        "MM006", "Invalid member rule", "Mapping rule for destination member '{0}' is invalid or conflicts with another rule",
        "MicroMapper", DiagnosticSeverity.Error, true);
    private static readonly DiagnosticDescriptor MapperShape = new(
        "MM007", "Unsupported mapper declaration", "Mapper '{0}' must be a top-level, non-generic, static partial class",
        "MicroMapper", DiagnosticSeverity.Error, true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var mappers = context.SyntaxProvider.ForAttributeWithMetadataName(
            MapperAttributeName,
            static (node, _) => node is ClassDeclarationSyntax,
            static (ctx, _) => (INamedTypeSymbol)ctx.TargetSymbol);

        context.RegisterSourceOutput(mappers.Combine(context.CompilationProvider), static (productionContext, pair) =>
            Generate(productionContext, pair.Left, pair.Right));
    }

    private static void Generate(SourceProductionContext context, INamedTypeSymbol mapper, Compilation compilation)
    {
        if (mapper.ContainingType is not null || mapper.TypeParameters.Length > 0 || !mapper.IsStatic ||
            mapper.DeclaringSyntaxReferences.Any(static r => r.GetSyntax() is not ClassDeclarationSyntax c || !c.Modifiers.Any(SyntaxKind.PartialKeyword)))
        {
            context.ReportDiagnostic(Diagnostic.Create(MapperShape, mapper.Locations.FirstOrDefault(), mapper.Name));
            return;
        }

        var generated = new StringBuilder();
        if (!mapper.ContainingNamespace.IsGlobalNamespace)
            generated.Append("namespace ").Append(mapper.ContainingNamespace.ToDisplayString()).AppendLine(";").AppendLine();

        generated.Append(AccessibilityText(mapper.DeclaredAccessibility)).Append(" static partial class ")
            .Append(Escape(mapper.Name)).AppendLine().AppendLine("{");
        var hasGeneratedMethod = false;
        foreach (var method in mapper.GetMembers().OfType<IMethodSymbol>().Where(static m => m.IsPartialDefinition))
            hasGeneratedMethod |= GenerateMethod(context, method, compilation, generated);
        if (!hasGeneratedMethod)
            return;
        generated.AppendLine("}");

        context.AddSource(HintName(mapper), SourceText.From(generated.ToString(), Encoding.UTF8));
    }

    private static bool GenerateMethod(SourceProductionContext context, IMethodSymbol method, Compilation compilation, StringBuilder output)
    {
        if (!method.IsStatic || method.TypeParameters.Length != 0 || method.Parameters.Length != 1 || method.ReturnsVoid || method.ReturnsByRef || method.Parameters[0].RefKind != RefKind.None ||
            method.Parameters[0].Type is not INamedTypeSymbol sourceType || method.ReturnType is not INamedTypeSymbol destinationType)
        {
            context.ReportDiagnostic(Diagnostic.Create(InvalidMethod, method.Locations.FirstOrDefault(), method.Name));
            return false;
        }

        var sourceProperties = sourceType.GetMembers().OfType<IPropertySymbol>()
            .Where(static p => !p.IsStatic && p.GetMethod is { DeclaredAccessibility: Accessibility.Public } && p.Parameters.Length == 0)
            .ToDictionary(static p => p.Name, StringComparer.Ordinal);
        var destinationMembers = destinationType.GetMembers().OfType<IPropertySymbol>()
            .Where(static p => !p.IsStatic && p.GetMethod is { DeclaredAccessibility: Accessibility.Public } && p.Parameters.Length == 0)
            .ToArray();
        var destinationProperties = destinationMembers
            .Where(static p => !p.IsStatic && p.SetMethod is { DeclaredAccessibility: Accessibility.Public } && p.Parameters.Length == 0)
            .ToArray();
        var explicitRules = new Dictionary<string, string>(StringComparer.Ordinal);
        var ignores = new HashSet<string>(StringComparer.Ordinal);
        var invalidRules = false;

        foreach (var attribute in method.GetAttributes())
        {
            var name = attribute.AttributeClass?.ToDisplayString();
            if (name == MapPropertyAttributeName && attribute.ConstructorArguments.Length == 2 &&
                attribute.ConstructorArguments[0].Value is string source && attribute.ConstructorArguments[1].Value is string destination)
            {
                if (explicitRules.ContainsKey(destination) || ignores.Contains(destination))
                {
                    context.ReportDiagnostic(Diagnostic.Create(InvalidRule, method.Locations.FirstOrDefault(), destination));
                    invalidRules = true;
                }
                else
                    explicitRules.Add(destination, source);
            }
            else if (name == MapIgnoreAttributeName && attribute.ConstructorArguments.Length == 1 && attribute.ConstructorArguments[0].Value is string ignored)
            {
                if (!ignores.Add(ignored) || explicitRules.ContainsKey(ignored))
                {
                    context.ReportDiagnostic(Diagnostic.Create(InvalidRule, method.Locations.FirstOrDefault(), ignored));
                    invalidRules = true;
                }
            }
        }

        var rules = new Dictionary<string, string>(StringComparer.Ordinal);
        var hasUnmappedProperties = false;
        foreach (var property in destinationProperties)
        {
            if (ignores.Contains(property.Name))
                continue;
            var sourceName = explicitRules.TryGetValue(property.Name, out var rule) ? rule : property.Name;
            if (sourceProperties.TryGetValue(sourceName, out var sourceProperty))
                rules[property.Name] = sourceName;
            else
            {
                context.ReportDiagnostic(Diagnostic.Create(Unmapped, property.Locations.FirstOrDefault(), property.Name));
                hasUnmappedProperties = true;
            }
        }

        foreach (var rule in explicitRules)
            if (destinationMembers.Any(p => p.Name == rule.Key) && sourceProperties.ContainsKey(rule.Value))
                rules[rule.Key] = rule.Value;

        foreach (var rule in explicitRules)
        {
            if (!destinationMembers.Any(p => p.Name == rule.Key) || !sourceProperties.ContainsKey(rule.Value))
            {
                context.ReportDiagnostic(Diagnostic.Create(InvalidRule, method.Locations.FirstOrDefault(), rule.Key));
                invalidRules = true;
            }
        }
        if (invalidRules || hasUnmappedProperties)
            return false;

        var viableConstructors = destinationType.InstanceConstructors
            .Where(static c => c.DeclaredAccessibility == Accessibility.Public)
            .Where(c => c.Parameters.All(p => FindSourceForConstructorParameter(p, sourceProperties, destinationType, rules) is not null))
            .ToArray();
        if (viableConstructors.Length != 1)
        {
            context.ReportDiagnostic(Diagnostic.Create(Construction, method.Locations.FirstOrDefault(), destinationType.ToDisplayString()));
            return false;
        }

        var constructor = viableConstructors[0];
        foreach (var parameter in constructor.Parameters)
        {
            var sourceProperty = FindSourceForConstructorParameter(parameter, sourceProperties, destinationType, rules)!;
            if (!IsCompatible(compilation, sourceProperty.Type, parameter.Type))
            {
                context.ReportDiagnostic(Diagnostic.Create(Incompatible, parameter.Locations.FirstOrDefault(), sourceProperty.Name, parameter.Name));
                return false;
            }
            if (CanBeNull(sourceProperty.Type) && !CanBeNull(parameter.Type))
            {
                context.ReportDiagnostic(Diagnostic.Create(Nullable, sourceProperty.Locations.FirstOrDefault(), sourceProperty.Name, parameter.Name));
                return false;
            }
        }

        foreach (var property in destinationProperties)
        {
            if (!rules.TryGetValue(property.Name, out var sourceName))
                continue;
            var sourceProperty = sourceProperties[sourceName];
            if (!IsCompatible(compilation, sourceProperty.Type, property.Type))
            {
                context.ReportDiagnostic(Diagnostic.Create(Incompatible, property.Locations.FirstOrDefault(), sourceName, property.Name));
                return false;
            }
            if (CanBeNull(sourceProperty.Type) && !CanBeNull(property.Type))
            {
                context.ReportDiagnostic(Diagnostic.Create(Nullable, sourceProperty.Locations.FirstOrDefault(), sourceName, property.Name));
                return false;
            }
        }

        var returnType = TypeName(method.ReturnType);
        var parameterType = TypeName(method.Parameters[0].Type);
        output.Append("    ").Append(AccessibilityText(method.DeclaredAccessibility)).Append(" static partial ")
            .Append(returnType).Append(' ').Append(Escape(method.Name)).Append('(')
            .Append(parameterType).Append(' ').Append(Escape(method.Parameters[0].Name)).AppendLine(")")
            .AppendLine("    {")
            .Append("        return new ").Append(TypeName(destinationType)).Append('(');
        for (var i = 0; i < constructor.Parameters.Length; i++)
        {
            if (i > 0) output.Append(", ");
            var sourceProperty = FindSourceForConstructorParameter(constructor.Parameters[i], sourceProperties, destinationType, rules)!;
            output.Append(Escape(method.Parameters[0].Name)).Append('.').Append(Escape(sourceProperty.Name));
        }
        var constructorProperties = new HashSet<string>(constructor.Parameters.Select(static p => p.Name), StringComparer.OrdinalIgnoreCase);
        var assignments = destinationProperties.Where(p => rules.ContainsKey(p.Name) && !constructorProperties.Contains(p.Name)).ToArray();
        if (assignments.Length > 0)
        {
            output.AppendLine(")").AppendLine("        {");
            foreach (var property in assignments)
                output.Append("            ").Append(Escape(property.Name)).Append(" = ")
                    .Append(Escape(method.Parameters[0].Name)).Append('.').Append(Escape(rules[property.Name])).AppendLine(",");
            output.AppendLine("        };");
        }
        else
            output.AppendLine(");");
        output.AppendLine("    }").AppendLine();
        return true;
    }

    private static IPropertySymbol? FindSourceForConstructorParameter(
        IParameterSymbol parameter,
        Dictionary<string, IPropertySymbol> sourceProperties,
        INamedTypeSymbol destinationType,
        Dictionary<string, string> rules)
    {
        var destinationProperty = destinationType.GetMembers().OfType<IPropertySymbol>()
            .FirstOrDefault(p => string.Equals(p.Name, parameter.Name, StringComparison.OrdinalIgnoreCase));
        var sourceName = destinationProperty is not null && rules.TryGetValue(destinationProperty.Name, out var mappedName)
            ? mappedName
            : parameter.Name;
        return sourceProperties.Values.FirstOrDefault(p => string.Equals(p.Name, sourceName, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsCompatible(Compilation compilation, ITypeSymbol source, ITypeSymbol destination) =>
        compilation is CSharpCompilation csharp && csharp.ClassifyConversion(source, destination).IsImplicit;

    private static bool CanBeNull(ITypeSymbol type) =>
        type.IsReferenceType && type.NullableAnnotation == NullableAnnotation.Annotated ||
        type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;

    private static string TypeName(ITypeSymbol type) => type.ToDisplayString(
        SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier));

    private static string AccessibilityText(Accessibility accessibility) => accessibility switch
    {
        Accessibility.Public => "public", Accessibility.Internal => "internal", Accessibility.Private => "private",
        Accessibility.Protected => "protected", Accessibility.ProtectedOrInternal => "protected internal",
        Accessibility.ProtectedAndInternal => "private protected", _ => "private"
    };

    private static string Escape(string identifier) => SyntaxFacts.GetKeywordKind(identifier) != SyntaxKind.None ? "@" + identifier : identifier;

    private static string HintName(INamedTypeSymbol mapper) => mapper.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
        .Replace("global::", string.Empty).Replace('<', '_').Replace('>', '_').Replace('.', '_') + ".g.cs";
}

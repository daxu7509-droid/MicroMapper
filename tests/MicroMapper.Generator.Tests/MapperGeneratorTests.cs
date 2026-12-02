using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using MicroMapper.Generator;
using Xunit;

namespace MicroMapper.Generator.Tests;

public sealed class MapperGeneratorTests
{
    [Fact]
    public void GeneratesConstructorMappingWithRenameAndIgnore()
    {
        const string source = """
            using MicroMapper;
            namespace Example;
            public sealed class Customer(string name, int age)
            {
                public string Name { get; } = name;
                public int Age { get; } = age;
            }
            public sealed class CustomerDto(string displayName, int age)
            {
                public string DisplayName { get; } = displayName;
                public int Age { get; } = age;
                public string Note { get; } = "default";
            }
            [Mapper]
            public static partial class CustomerMaps
            {
                [MapProperty(nameof(Customer.Name), nameof(CustomerDto.DisplayName))]
                [MapIgnore(nameof(CustomerDto.Note))]
                public static partial CustomerDto ToDto(Customer source);
            }
            """;

        var result = Run(source);

        Assert.DoesNotContain(result.GeneratorDiagnostics, static d => d.Severity == DiagnosticSeverity.Error);
        Assert.DoesNotContain(result.CompilationDiagnostics, static d => d.Severity == DiagnosticSeverity.Error);
        var generated = Assert.Single(result.GeneratedSources);
        Assert.Contains("new global::Example.CustomerDto(source.Name, source.Age)", generated);
    }

    [Fact]
    public void ReportsUnmappedWritableDestinationProperty()
    {
        const string source = """
            using MicroMapper;
            public sealed class Input { public string Name { get; set; } = ""; }
            public sealed class Output
            {
                public string Name { get; set; } = "";
                public int RequiredValue { get; set; }
            }
            [Mapper]
            public static partial class Maps
            {
                public static partial Output Convert(Input source);
            }
            """;

        var result = Run(source);

        var diagnostic = Assert.Single(result.GeneratorDiagnostics, static d => d.Id == "MM003");
        Assert.Contains("RequiredValue", diagnostic.GetMessage());
        Assert.Empty(result.GeneratedSources);
    }

    [Fact]
    public void ReportsIncompatibleMemberTypes()
    {
        const string source = """
            using MicroMapper;
            public sealed class Input { public string Name { get; set; } = ""; }
            public sealed class Output { public int Name { get; set; } }
            [Mapper]
            public static partial class Maps
            {
                public static partial Output Convert(Input source);
            }
            """;

        var result = Run(source);

        Assert.Contains(result.GeneratorDiagnostics, static d => d.Id == "MM004");
    }

    [Fact]
    public void ReportsNullableSourceMappedToNonNullableDestination()
    {
        const string source = """
            #nullable enable
            using MicroMapper;
            public sealed class Input { public string? Name { get; set; }
            }
            public sealed class Output { public string Name { get; set; } = ""; }
            [Mapper]
            public static partial class Maps
            {
                public static partial Output Convert(Input source);
            }
            """;

        var result = Run(source);

        Assert.Contains(result.GeneratorDiagnostics, static d => d.Id == "MM005");
    }

    private static GeneratorTestResult Run(string source)
    {
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest);
        var syntaxTree = CSharpSyntaxTree.ParseText(source, parseOptions);
        var references = GetPlatformReferences().Add(MetadataReference.CreateFromFile(typeof(MapperAttribute).Assembly.Location));
        var compilation = CSharpCompilation.Create(
            assemblyName: "GeneratorTestAssembly",
            syntaxTrees: [syntaxTree],
            references: references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new MapperGenerator().AsSourceGenerator()],
            parseOptions: parseOptions);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);
        var generatorResult = Assert.Single(driver.GetRunResult().Results);
        return new GeneratorTestResult(
            generatorResult.Diagnostics,
            outputCompilation.GetDiagnostics(),
            generatorResult.GeneratedSources.Select(static s => s.SourceText.ToString()).ToImmutableArray());
    }

    private static ImmutableArray<MetadataReference> GetPlatformReferences()
    {
        var paths = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"))?.Split(Path.PathSeparator)
            ?? throw new InvalidOperationException("The runtime did not provide trusted platform assemblies.");
        return paths.Select(static path => MetadataReference.CreateFromFile(path)).ToImmutableArray<MetadataReference>();
    }

    private sealed record GeneratorTestResult(
        ImmutableArray<Diagnostic> GeneratorDiagnostics,
        ImmutableArray<Diagnostic> CompilationDiagnostics,
        ImmutableArray<string> GeneratedSources);
}

# Architecture

## 1. High-level shape

The preferred direction is compile-time mapping generation with a small runtime contract.

Proposed repository layout:

```text
MicroMapper.sln
src/
  MicroMapper/
  MicroMapper.Generator/
  MicroMapper.Abstractions/       # only if a real separation is justified
  MicroMapper.Dapper/             # future, optional package
tests/
  MicroMapper.Tests/
  MicroMapper.Generator.Tests/
  MicroMapper.IntegrationTests/
benchmarks/
  MicroMapper.Benchmarks/
samples/
  MicroMapper.Samples/
docs/
```

Do not create every project immediately. Start with the smallest structure that keeps generator and runtime concerns cleanly separated. `MicroMapper.Abstractions` should exist only if compile-time attributes/contracts need a separate dependency boundary.

## 2. Responsibilities

### MicroMapper
- Public mapping contracts and any minimal runtime helpers.
- Shared conversion primitives only when required by generated code.
- No database-provider references, SQL abstractions, or connection management.

### MicroMapper.Generator
- Roslyn incremental source generator.
- Initially target .NET 10 for the generator assembly and reference Roslyn as a private build dependency. This limits analyzer loading to compatible .NET 10 compiler hosts; validate that toolchain and revisit host compatibility if broader support is required.
- Pack the generator assembly under `analyzers/dotnet/cs`; it is not a runtime reference of generated applications.
- Reads mapping declarations and semantic type information.
- Validates source/destination member compatibility.
- Emits deterministic C# implementation code.
- Reports diagnostics for invalid or unsupported declarations.

### MicroMapper.Dapper (future)
- Optional database query and row-materialisation experience.
- Depends on the core only where useful; core must never depend on it.
- Provider-neutral at its public boundary where practical, with `DbConnection`/`DbDataReader`-based integration.
- Keep query execution and mapping/materialisation responsibilities clearly separated.

## 3. Mapping model

The mapping declaration should identify:
- Source type.
- Destination type.
- Mapping method or generated implementation identity.
- Member rules that are explicit or safely inferred.
- Custom conversion functions where needed.
- Null and collection behaviour.

A partial method or interface-based declaration can be evaluated as the primary user experience. Select one approach after a small prototype comparing ergonomics, diagnostics, generated-code quality, and language constraints. Do not expose multiple competing declaration models in the MVP.

Illustrative concept only:

```csharp
[GenerateMapping]
public partial class CustomerMapper
{
    public partial CustomerDto ToDto(Customer source);
}
```

This is not a final API commitment. Confirm the exact attribute, declaration rules, supported method signatures, and generated implementation strategy through a prototype.

## 4. Execution model

1. Consumer declares a mapping.
2. Roslyn incremental generator discovers the declaration.
3. Generator resolves source/destination symbols.
4. Generator builds a mapping model.
5. Validation produces diagnostics.
6. Generator emits C# implementation.
7. Consumer compiles generated code into its assembly.
8. Mapping executes as normal compiled C#.

The normal path should not perform runtime member discovery or build expression trees.

## 5. Mapping pipeline inside the generator

Suggested internal stages:
- Declaration discovery.
- Semantic analysis.
- Mapping model construction.
- Member matching / explicit rule resolution.
- Conversion resolution.
- Nullability and construction analysis.
- Diagnostic collection.
- Code emission.

Keep these stages separate so that diagnostics and tests can target each one. Internal types should represent mapping intent, not mirror another library's internal object model.

## 6. Construction and accessibility

The MVP should support a clearly defined set of destination construction patterns:
- Public parameterless constructor plus writable destination members; and/or
- A selected constructor whose parameters can be matched unambiguously.

Choose the smallest useful subset after a prototype. Do not silently bypass access modifiers or generate reflection to reach inaccessible members.

## 7. Extensibility

Potential future extension points:
- User-supplied conversion methods.
- Explicit member mapping declarations.
- Before/after hooks only if a concrete use case justifies them.
- Collection strategies.
- Optional dependency-injection integration.

Do not introduce a general plugin framework in the first release.

## 8. Dependency direction

```text
Consumer application
   |             |
   v             v
MicroMapper       MicroMapper.Generator (analyzer/source-generator reference)
   |
   +---- no dependency on SQL or database providers

Consumer application
   |
   v
MicroMapper.Dapper (future optional package)
   |
   +---- may use MicroMapper concepts/runtime helpers
   +---- integrates with ADO.NET abstractions
```

The generator is normally consumed as an analyzer/source-generator package, not as a runtime dependency.

## 9. Important design questions to resolve

- Attribute-based class declarations vs interface declarations vs partial methods.
- Whether mappings are generated only in the consumer assembly.
- How to represent mapping direction and reverse mappings without magic.
- Constructor selection rules.
- Whether private/internal members are supported and under what constraints.
- How custom conversions are declared and selected.
- How generated code is named and where it is emitted.
- How diagnostics distinguish warnings from errors.

Record material decisions in `docs/decisions/`.

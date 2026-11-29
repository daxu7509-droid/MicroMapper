# MicroMapper vision

## 1. Problem

.NET applications frequently translate data between objects: API request/response models, domain models, persistence models, event contracts, and database result rows. Mapping code can become repetitive and difficult to maintain. Runtime-configured mapping can also hide behaviour, defer errors until execution, and introduce overhead.

MicroMapper aims to make these translations explicit and verifiable while retaining the convenience of generated code.

## 2. Product statement

MicroMapper is a compile-time-oriented mapping toolkit for .NET. Developers declare the mapping they want; tooling validates it and generates ordinary C# code that performs the mapping.

A separate optional data-access package may later reuse the same philosophy to materialise database rows efficiently.

## 3. Target users

- .NET application developers working with DTOs and domain models.
- Teams with large models or many mapping definitions.
- Services where predictable latency and allocation behaviour matter.
- Applications using trimming or Native AOT.
- Developers who want mapping failures surfaced during build rather than in production.

## 4. Goals

1. Make mapping intent explicit and discoverable in source.
2. Catch missing or incompatible mappings at compile time where possible.
3. Generate readable, debuggable C#.
4. Support common real-world shapes: properties, fields where explicitly enabled, nested objects, collections, nullable values, enums, and custom conversions.
5. Keep the runtime small and independent from database access.
6. Provide strong tests and credible benchmarks.
7. Leave room for a separately versioned database materialisation package.

## 5. Non-goals for the initial release

- A universal convention engine that guesses every mapping.
- Runtime discovery of arbitrary types and members.
- A global mapping registry or mutable global configuration.
- A dependency-injection framework.
- SQL generation, ORM tracking, migrations, or connection pooling in the core package.
- A promise to support every possible .NET type shape in version one.
- Matching another library's API for familiarity.

## 6. Design values

### Explicit over magical
A developer should be able to find the mapping declaration and understand why each destination member receives its value.

### Build-time feedback over runtime surprises
Ambiguous, missing, or unsupported mappings should produce useful diagnostics during compilation wherever feasible.

### Generated code over opaque machinery
Generated output should be ordinary C# that developers can inspect, debug, and profile.

### Small core over bundled kitchen sink
Keep mapping independent from data access and optional integrations.

### Evidence over performance claims
Use benchmarks with realistic data and equivalent semantics. Optimise based on measurement.

## 7. Success criteria

A useful first release should:
- Map common flat and nested DTOs.
- Handle nullability and collection semantics deliberately.
- Provide clear diagnostics for unsupported or ambiguous mappings.
- Generate deterministic, compilable source.
- Have a small runtime footprint.
- Have documentation and samples sufficient for adoption.
- Demonstrate performance with reproducible benchmarks, without promising universal superiority.

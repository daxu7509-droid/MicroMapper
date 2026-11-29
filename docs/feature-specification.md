# Initial feature specification

This document defines a candidate MVP. Items are not complete until implementation and tests demonstrate them.

## P0 — foundation

- .NET 10 solution and consistent build configuration.
- Nullable reference types enabled.
- Unit-test project and generator test harness.
- Source generator using Roslyn incremental APIs.
- One explicit mapping declaration model.
- Deterministic generated C#.
- Clear diagnostics for invalid declarations.
- Basic documentation and runnable sample.

## P1 — basic object mapping

- Primitive and same-type member assignment.
- Compatible implicit conversions, with conservative rules.
- Explicit custom conversion support.
- Nullable reference type analysis.
- Public writable properties.
- Supported destination construction pattern(s).
- Flat source-to-destination mapping.
- Renamed member mapping through one explicit mechanism.

## P2 — common object graphs

- Nested object mapping.
- Nested null handling.
- Arrays and common generic collections.
- Collection element mapping.
- Enum mapping with defined rules.
- Constructor-based destination creation, if not already included.
- Clear errors for recursive or unsupported shapes.

## P3 — production readiness

- Strong diagnostic catalogue.
- Generated code readability and IDE navigation.
- Trimming and Native AOT validation sample.
- Package build and local package-consumption test.
- Benchmark suite and baseline results.
- API compatibility review.

## Explicitly deferred

- Reverse-map inference.
- Global profiles and runtime registration.
- Runtime reflection fallback as a default.
- Runtime expression-tree compilation.
- Deep object graph mutation.
- Polymorphic mapping conventions.
- Circular-reference preservation.
- Runtime configuration DSL.
- Database query execution and SQL generation.
- Automatic DI registration.

## Behaviour requiring a deliberate decision

For each feature, document expected semantics before implementation:
- Null source object.
- Null source member.
- Null destination member.
- Read-only destination property.
- Init-only property.
- Constructor ambiguity.
- Missing source member.
- Multiple possible source members.
- Numeric narrowing and overflow.
- Enum values not defined in destination enum.
- Collection with null elements.
- Recursive type graph.
- Custom conversion exception.

The generator should fail with actionable diagnostics for ambiguous or unsupported cases rather than silently guessing.

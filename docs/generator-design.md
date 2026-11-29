# Source generator design

## 1. Objective

Generate compile-time mapping implementations using Roslyn incremental source generation. The generated code should be ordinary C#, deterministic, nullable-aware, and suitable for trimming/AOT.

## 2. Discovery

Discover only declarations that explicitly opt into MicroMapper. Avoid scanning every class in the consumer project for convention-based mapping.

Use incremental generator APIs and keep syntax filtering cheap. Resolve symbols only for candidate declarations.

## 3. Semantic model

Build an internal immutable representation containing:
- Mapper declaration symbol.
- Mapping method symbol.
- Source and destination type symbols.
- Destination construction strategy.
- Per-member source and destination symbols.
- Conversion strategy.
- Nullability information.
- Diagnostics.

Do not retain mutable Roslyn state unnecessarily across pipeline stages.

## 4. Validation

Validate at least:
- Supported declaration shape.
- Partial method/class requirements, if applicable.
- Source and destination types are accessible.
- Destination construction is supported.
- Every required destination member has a valid assignment or documented default rule.
- Conversion is legal and safe under MicroMapper's rules.
- Member mapping is not ambiguous.
- Generated member names do not collide.
- Nullable flow is handled correctly.

## 5. Diagnostics

Diagnostics should have stable IDs, severity, precise source locations, and actionable messages.

Candidate categories:
- Invalid mapper declaration.
- Unsupported method signature.
- Destination cannot be constructed.
- Destination member not mapped.
- Ambiguous source member.
- Incompatible member types.
- Unsupported collection type.
- Unsupported nested mapping.
- Potential nullable assignment.
- Duplicate or conflicting explicit rule.

Create a diagnostic catalogue in code and test each diagnostic. Final IDs and severities should be selected during implementation.

## 6. Code emission

- Emit deterministic output.
- Use fully qualified type names where needed to avoid namespace ambiguity.
- Escape identifiers correctly.
- Preserve nullable annotations.
- Avoid unnecessary temporary variables.
- Generate code that is readable in IDEs.
- Do not depend on reflection or runtime registration.
- Add generated-code headers and stable hint names.

## 7. Testing

Use Roslyn compilation tests to verify:
- Generated source text where useful.
- Compilation success and failure.
- Diagnostic ID, severity, message, and location.
- Multiple mapping declarations.
- Incremental behaviour where practical.
- Nullable-enabled projects.
- Generic and nested type cases.

Also include consumer-project integration tests that reference the generator as an analyzer.

## 8. Open questions

- Exact supported C# language versions.
- Attribute location and metadata naming.
- Partial method signature restrictions.
- Whether generated implementation is in the same partial type.
- How generic mapper types are supported.
- How to handle conditional compilation.
- How to support mappings across assembly boundaries.

Resolve these with a minimal prototype before building a large generator.

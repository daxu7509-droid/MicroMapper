# ADR 0001: Initial architecture direction

- Status: Proposed
- Date: 2026-11-29

## Context

MicroMapper is intended to provide object mapping for .NET with explicit behaviour, compile-time feedback, good performance, and a small runtime footprint. There is also interest in Dapper-like database materialisation, but combining database concerns with the core mapper would make the core heavier and less focused.

The design must be independently developed and must not simply reproduce AutoMapper's architecture or API.

## Decision

Propose the following direction for the initial implementation:

1. Use a Roslyn incremental source generator as the primary mapping execution model.
2. Generate ordinary C# mapping implementations.
3. Prefer explicit declarations over global runtime configuration and assembly scanning.
4. Keep runtime reflection out of the normal generated execution path.
5. Keep core mapping independent of SQL and database providers.
6. Explore database functionality in a separate optional package after the core is proven.
7. Target .NET 10 initially.

## Consequences

Positive:
- Mapping errors can be detected during compilation.
- Generated code is inspectable and debuggable.
- Runtime work can be small and predictable.
- AOT and trimming compatibility are easier to reason about.
- Database functionality does not burden core users.

Trade-offs:
- Source-generator design and diagnostics require upfront work.
- Some dynamic scenarios may not fit compile-time generation.
- Generated code can become complex for nested or generic mappings.
- Database result schemas may require a separate runtime strategy.

## Revisit when

- The declaration model proves awkward in real consumer code.
- Generator constraints make common use cases impractical.
- A runtime fallback is required by a clearly demonstrated scenario.
- Database functionality requires a different package boundary.

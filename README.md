# MicroMapper

MicroMapper is a modern .NET object-mapping and data-materialisation toolkit. Its goal is to make mapping explicit, fast, predictable, easy to debug, and friendly to trimming and Native AOT.

This repository is being designed from first principles. It must not be a source-level or architectural copy of AutoMapper or Dapper. Learn from the problems these tools solve, but choose distinct concepts, APIs, implementation structures, naming, documentation, and code.

## Current direction

- Target .NET 10 initially; keep the design portable where practical.
- Prefer compile-time mapping generation over runtime reflection.
- Make mapping intent visible in user code.
- Keep the core mapping package independent of database providers and SQL.
- Consider database querying/materialisation as a separate package, tentatively `MicroMapper.Dapper`.
- Prioritise correctness, diagnostics, performance, testability, and maintainability over feature count.

## Documentation map

- `AGENTS.md`: instructions for Codex and other coding agents.
- `docs/vision.md`: problem, users, goals, non-goals.
- `docs/architecture.md`: proposed technical architecture and package boundaries.
- `docs/api-design.md`: API principles and illustrative syntax.
- `docs/feature-specification.md`: functional requirements and edge cases.
- `docs/generator-design.md`: source-generator design and diagnostics.
- `docs/data-access.md`: future database integration direction.
- `docs/performance.md`: performance goals and benchmark approach.
- `docs/testing.md`: test strategy and quality gates.
- `docs/roadmap.md`: staged implementation plan.
- `docs/decisions/0001-initial-architecture.md`: initial architecture decision record.

## Important status

These documents describe an initial product direction, not a claim that every design decision is final. Before implementing a major feature, inspect the current code and tests, identify ambiguities, and propose a small design decision where needed. Update the documentation when implementation decisions change.

## Suggested first task

Ask Codex to read `AGENTS.md` and all relevant documents, inspect the repository, then produce a proposed solution structure and a milestone-one implementation plan. Do not start implementing the entire library in one task.

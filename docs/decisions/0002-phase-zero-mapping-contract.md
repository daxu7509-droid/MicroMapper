# ADR 0002: Phase 0 mapping contract prototype

- Status: Prototype
- Date: 2026-11-29
- Supersedes: None

## Context

The initial architecture left the declaration form, destination construction, unmapped member behavior, and nullability rules open. The Phase 0 prototype needs a small contract to evaluate generator ergonomics without attempting nested mappings or database features.

## Prototype decision

The first prototype uses:

1. A top-level static partial mapper class marked with `[Mapper]`.
2. A one-way static partial method with one non-null source parameter and a typed destination return.
3. Same-name public property matching by default.
4. `[MapProperty(sourceName, destinationName)]` for explicit renames.
5. `[MapIgnore(destinationName)]` to retain a destination property's constructor/default value.
6. A public destination constructor is eligible when its parameters can be satisfied from readable source properties. Exactly one eligible constructor is required.
7. Remaining public writable destination properties must be mapped or explicitly ignored.
8. Only implicit type conversions are generated. Nullable source members cannot flow into non-nullable destinations.
9. Mapping is flat. Nested mappings, collections, custom conversions, nullable source objects, and runtime cycle handling are outside this prototype.

The generated implementation is ordinary C# and uses direct property access and constructor calls.

## Consequences and known prototype limits

- The strict unmapped-property rule prevents silent data loss but may be verbose for DTOs with many destination defaults. The sample uses `MapIgnore` to make that intent visible.
- Constructor parameter matching and destination property matching need broader coverage before this becomes a stable API. The prototype currently favors simple public property/constructor shapes.
- The generator references Roslyn assemblies from the installed SDK to avoid introducing package dependencies during the prototype. This is a local development arrangement, not yet a publishable analyzer package contract.
- The generator currently targets .NET 10. Its analyzer host compatibility and package layout remain Phase 0 decisions; verify in supported Visual Studio and command-line builds before release.
- Diagnostics and generated output require dedicated test coverage before this contract can be considered production-ready.

## Revisit when

- The consumer sample or real usage exposes awkward declaration or constructor rules.
- A second mapping scenario demonstrates a need for custom conversions, nested mappings, or collection behavior.
- Analyzer package consumption is tested outside a project-reference prototype.
- AOT/trimming validation reveals constraints in the generated code or package setup.

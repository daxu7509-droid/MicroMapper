# Instructions for coding agents

## Before changing code
1. Read this file and the relevant documents under `docs/`.
2. Inspect the existing solution, project files, tests, and current implementation. Do not assume the repository is empty.
3. State the intended change, affected projects, compatibility implications, and tests.
4. Prefer small, reviewable changes. Do not implement unrelated features.

## Product principles
- MicroMapper is an independently designed library, not an AutoMapper clone.
- Do not copy AutoMapper or Dapper source code, internal architecture, documentation, examples, distinctive wording, or implementation details.
- Do not reproduce familiar APIs merely with a `J` prefix. Any API similarity must be justified by broad .NET conventions and independently designed semantics.
- Prefer explicit mapping declarations, compile-time diagnostics, generated ordinary C# code, and predictable execution.
- Keep mapping core independent of SQL, database providers, and connection management.
- Avoid runtime reflection in the normal generated execution path. Reflection-based fallback is not a default requirement; propose it separately and justify its costs and AOT implications.
- Avoid global mutable configuration, hidden conventions, service-locator patterns, and surprising implicit behaviour.
- Do not add dependencies without explaining why they are needed.

## Engineering rules
- Use nullable reference types.
- Enable analyzers and treat important warnings as errors where practical.
- Use clear naming and small cohesive types.
- Public APIs require XML documentation.
- Validate arguments at public boundaries; avoid repeated validation in hot paths when the generated contract already guarantees safety.
- Do not swallow exceptions. Error messages should identify the mapping or materialisation operation.
- Preserve cancellation support in asynchronous APIs.
- Do not use `async` when no asynchronous operation is performed.
- Avoid unnecessary allocations, boxing, LINQ in hot paths, and per-row reflection.
- Do not prematurely optimise without benchmark evidence.
- Keep public API surface small until usage demonstrates a need.

## Source generator rules
- Generated code must be deterministic and stable.
- Generated code must compile with nullable enabled.
- Diagnostics should explain the problem and, where possible, show how to fix it.
- Do not generate code that relies on private implementation details of the consumer.
- Test generated output and compile-time diagnostics, not only runtime results.
- Support incremental generation; avoid rescanning or recomputing unrelated syntax.

## Tests and quality
- Add tests for successful mapping, null behaviour, edge cases, diagnostics, and regression scenarios.
- Add tests for nested objects and collections before declaring those features complete.
- Build the full solution and run relevant tests after each meaningful change.
- Benchmark hot paths against hand-written mapping and relevant alternatives, using equivalent semantics.
- Never claim a performance improvement without reproducible benchmark results.

## Working style
- If requirements conflict or are underspecified, explain the options and recommend one before making a breaking decision.
- Do not silently change public APIs.
- Update docs and decision records when architecture or behaviour changes.
- Keep TODOs specific and actionable; do not create placeholder implementations that appear complete.
- At the end of a task, report: files changed, behaviour added, tests run and results, known limitations, and next suggested task.

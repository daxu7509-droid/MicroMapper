# Roadmap

The roadmap is intentionally staged. Do not start all phases at once.

## Phase 0 — repository and design spike

- Inspect repository state.
- Confirm SDK and build conventions.
- Prototype one mapping declaration model.
- Verify generated partial implementation compiles.
- Verify a useful diagnostic can be reported.
- Decide project boundaries and record the decision.

Exit criteria: a minimal end-to-end mapping works in a consumer project.

## Phase 1 — MVP flat mapping

- Scalar members.
- Explicit renamed-member rule.
- Destination construction.
- Nullability analysis.
- Generator diagnostics.
- Unit and generator tests.
- First sample.

Exit criteria: stable documented behaviour for flat DTO mapping.

## Phase 2 — object graphs

- Nested objects.
- Arrays and common collections.
- Element conversion.
- Null collection and null element rules.
- Expanded diagnostic coverage.

Exit criteria: common API/domain DTO scenarios are covered by tests.

## Phase 3 — quality and release readiness

- Generated code review.
- Package layout and versioning.
- Trimming/AOT sample.
- Benchmark baseline.
- README and usage documentation.
- CI build and test pipeline.

Exit criteria: a developer can install, use, debug, and understand the package.

## Phase 4 — database spike

- Create isolated `MicroMapper.Dapper` prototype.
- Evaluate DbDataReader materialisation.
- Evaluate generated vs runtime materialiser.
- Benchmark against hand-written reader mapping.
- Decide whether query execution belongs in the first database release.

Exit criteria: evidence-based decision to proceed, revise, or stop.

## Codex task sequence

1. Read all project instructions and docs.
2. Inspect repository and report current state.
3. Propose a minimal solution structure.
4. Prototype Phase 0 only.
5. Run build/tests and report results.
6. Update docs with decisions.
7. Wait for review before proceeding to Phase 1.

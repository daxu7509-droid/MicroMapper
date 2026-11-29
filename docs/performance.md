# Performance and benchmarking

## 1. Principles

Performance is a design objective, not a marketing assertion. Benchmark realistic workloads and compare equivalent behaviour.

## 2. Expected characteristics

The generated mapping path should aim for:
- Direct property/field access where supported.
- No runtime member discovery.
- No expression-tree compilation.
- No per-call mapping-plan construction.
- Minimal temporary allocations.
- No boxing for common typed paths where avoidable.
- Predictable nested and collection mapping.

Do not promise zero allocations: creating destination objects and collections naturally allocates.

## 3. Benchmark scenarios

Create BenchmarkDotNet cases for:
- Flat DTO mapping.
- Nested object mapping.
- Collection mapping at small, medium, and large sizes.
- Nullable members.
- Custom conversion.
- Cold start and steady-state where relevant.
- Database row materialisation in the future data package.

Compare:
- Hand-written mapping baseline.
- MicroMapper generated mapping.
- Other libraries only where the comparison is fair and their usage/licensing permits it.

## 4. Measurement rules

- Use Release builds.
- Record runtime, SDK, OS, CPU, and benchmark configuration.
- Use the same input data and output semantics.
- Report mean, distribution/error, and allocated bytes.
- Avoid conclusions from a single run.
- Keep benchmark code in the repository.
- Do not turn benchmark numbers into guarantees for all applications.

## 5. Performance gates

Do not optimise speculative hotspots before a baseline exists. Any optimisation must preserve correctness and have a benchmark or allocation result showing why it is worthwhile.

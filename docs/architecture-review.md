# MicroMapper architecture review

**Status:** Review of the proposed design; no implementation decisions are committed by this document.  
**Review date:** 2026-11-29

## Executive summary

The overall direction is sound: generate ordinary C# for declared mappings, keep SQL and database access out of the core, and make behavior explicit. An incremental Roslyn generator is a good foundation for a library whose main promise is build-time validation and a reflection-free hot path. It should remain an implementation choice to validate with a small prototype, rather than a goal in itself.

The current documentation is a useful set of principles, but not yet an implementable contract. It repeatedly lists important questions without assigning behavior. The greatest risks are (1) an attribute/partial-method API that cannot express real mappings cleanly, (2) ambiguous nullability and construction semantics, (3) recursive and generic mapping graphs that make generator analysis and emitted code difficult, and (4) treating database materialisation as if its schema and conversion problems were the same as object-to-object mapping.

Recommended first design: a source generator package and a tiny runtime/attribute package, consumed through a partial mapper declaration. Use explicit property rules and typed mapper methods; keep generated methods statically typed. Support a deliberately narrow destination construction model and common collections first. Give the database package its own reader materialisation engine over `DbDataReader`; share policy only where semantics truly match, not a runtime engine or mapping-plan abstraction.

## Repository state and scope

The repository currently contains `AGENTS.md`, `README.md`, and the Markdown documents listed in the README. It has no solution, project files, source code, tests, or benchmarks. Consequently, this review assesses the written proposal and does not claim to validate a running implementation, build conventions, or actual performance. The current documents are internally consistent on product values, but several proposed requirements conflict in scope or are underspecified, as detailed below.

## Findings on the existing documentation

### Inconsistencies and gaps

1. **The package boundary is undecided in more than one place.** The architecture sketch includes an `Abstractions` project only if justified, while the generator needs attributes/contracts available to consumers at compile time. The smallest likely arrangement is a runtime package containing public attributes/contracts plus a separate generator package. This should be proven with analyzer package consumption before creating an extra abstractions package.
2. **The generator is required before its user declaration is chosen.** The API, architecture, and generator documents all list partial methods, interfaces, attributes, and member attributes as alternatives. This blocks meaningful diagnostic design and generated-code tests. Phase 0 should compare only a small number of end-to-end declarations and choose one.
3. **“Every required destination member” has no definition.** It is unclear whether an unmapped writable property is an error, retains a constructor/default value, or is ignored. A default policy is essential: silently defaulting required data can produce valid but incorrect objects.
4. **Null source object behavior conflicts with a non-nullable generated signature.** The examples use a non-nullable source parameter while the test matrix asks what happens when the source object is null. Decide whether callers pass nullable sources, whether generated methods guard, or whether null is rejected by contract. Do not leave this to generated nullable warnings.
5. **Null collection policy needs to be reconciled with non-nullable destination members.** “Preserve null” and “be nullable-correct” cannot both be defaults for a non-nullable destination collection. Define independent rules for nullable and non-nullable targets, and reject unsafe assignments unless an explicit policy is selected.
6. **“Fields where explicitly enabled” introduces a second member model.** Fields should be deferred until a real use case requires them. Properties, constructors, and init-only setters already require careful accessibility and nullability rules.
7. **The database package name and product scope are unsettled.** `MicroMapper.Dapper` invites confusion with a specific existing product and suggests query-helper compatibility. The package should have a neutral name such as `MicroMapper.Data` or `MicroMapper.DataReader`; decide after the reader-only prototype and package-name review. Avoid implying a clone or compatibility layer.
8. **The success criteria mix goals and release gates.** “High performance,” “AOT friendly,” “common real-world shapes,” and “strong diagnostics” need measurable scope. Define supported language/TFM combinations, package size/dependency constraints, diagnostic coverage, and benchmark scenarios before claiming release readiness.

### Unrealistic assumptions and technical limits

- A generator cannot prove arbitrary user conversion code is safe, non-throwing, allocation-free, or semantically lossless. It can validate method signatures and make invocation explicit; conversion behavior remains user code.
- Build-time generation does not automatically guarantee Native AOT or trimming compatibility. Generated code can still call reflection-based APIs, inaccessible members, or unsupported runtime helpers. Verify with a published trimmed/AOT consumer.
- “Compile-time mapping” cannot know runtime values, dynamic database schemas, polymorphic runtime types, or whether user conversion methods behave correctly.
- Incremental generation improves invalidation and tooling integration, but does not itself make analysis fast or correct. Semantic model retention, equality, diagnostics stability, and generated hint naming still matter.
- Generated source can be readable for flat assignments; deeply nested collection expressions, constructor selection, null propagation, and generic recursion can produce large and hard-to-debug output. Readability and code-size limits need validation in the prototype.
- A runtime fallback for arbitrary object mapping materially changes trimming, AOT, performance, and error timing. It should not be treated as a low-cost escape hatch.

### Unnecessary complexity to avoid

Do not begin with general profiles, mapping registries, bidirectional inference, hooks, plugin systems, arbitrary collection factories, configurable policies, polymorphic dispatch, circular-reference preservation, or a runtime reflection fallback. These features multiply interactions among null, construction, conversion, and graph semantics. Add only when a concrete use case and a design that preserves predictable behavior exist.

## Challenge of the core architecture

### Incremental source generation

**Recommendation: retain it as the primary execution model, with a Phase 0 proof.** It matches explicit declarations, compile-time diagnostics, generated ordinary code, and AOT goals. It also keeps the hot path simple: a typed method call and ordinary assignments. A hand-written mapper remains the performance and semantic baseline.

Prototype these points before committing to a public contract:

- Can a consumer reference runtime attributes and the generator as an analyzer with a straightforward NuGet setup?
- Can the generator produce useful errors at declaration/member locations, including a missing required target member?
- Does a partial method or partial class declaration support the required accessibility, generic containing types, nullable signatures, and language versions?
- Are generated files deterministic and stable when unrelated syntax changes?
- Does generated code compile in a nullable-enabled project without relying on consumer-private implementation details?

Incremental generation is not necessary merely to emit a few methods, but selecting `IIncrementalGenerator` from the start is sensible because it is the supported model for new generators. Keep the pipeline small: syntax filter, symbol resolution, immutable per-declaration model, validation, emission. Avoid a speculative framework of many stages.

### Declaration API

Prefer a single partial mapper class with typed partial methods. This gives generated code a natural home, keeps mapping calls statically typed, and avoids a runtime registry. One-way mapping declarations should be explicit. Do not infer a reverse method.

For renamed members, use a method-level rule referencing source and destination member names. For example:

```csharp
[Mapper]
public static partial class CustomerMaps
{
    [MapProperty(nameof(Customer.Name), nameof(CustomerDto.DisplayName))]
    public static partial CustomerDto ToDto(Customer source);
}
```

`nameof` avoids stringly-typed member names while remaining valid in attributes. The generator must verify each name against the method's source and destination types, reject duplicate/conflicting rules, and diagnose unmatched required destination members. This is illustrative syntax, not a frozen API. Keep the attribute type small and place it with consumer-facing contracts.

A method body supplied by the user should be the escape hatch for a whole mapping the generator cannot express, rather than introducing a second runtime configuration model. If partial methods prove too restrictive in Phase 0, compare them against an interface declaration; do not ship both models.

### Construction and member rules

Start with destination construction through either:

1. A public parameterless constructor followed by public settable/init-only properties; or
2. One explicitly selected public constructor whose parameters are all satisfied by mapped source values, with remaining writable members handled by the same member rules.

Do not implement heuristic “best constructor” selection in the first release. If multiple constructors are viable, require an explicit selection or report ambiguity. Never generate access to private members. Treat init-only properties as assignments during construction; verify language and emission constraints in the prototype.

An unmapped destination member should be an error when it is a required constructor parameter or a public writable property with no explicit default policy. A narrowly scoped ignore/default rule may be added if real code needs it, but its meaning should be visible at the mapping declaration. Avoid assuming that every destination property must be copied: destination-only values may be intentionally initialized by the destination constructor. The API needs an explicit distinction between a constructor-owned value and an accidentally omitted mapping.

### Nullability

Adopt these initial rules unless a prototype reveals an essential alternative:

- Mapping a non-null source reference parameter has a non-null input contract. A caller passing null violates that contract; generated code need not add a redundant guard. A nullable source parameter must have explicitly documented behavior, preferably returning a nullable destination and short-circuiting on null.
- A nullable source member cannot flow to a non-nullable destination without an explicit policy. Report a diagnostic; do not insert `!`, a default, or a throw silently.
- A non-null source member may flow to a nullable destination.
- For nested references, preserve null only when the target is nullable. For non-null targets, require an explicit null policy or reject the mapping.
- Preserve a null collection when the target is nullable. For a non-null target, diagnose a nullable source collection absent an explicit null-to-empty or error policy. Do not turn null into empty implicitly.
- Null collection elements follow the element nullability contract. Preserve only when target element type is nullable; otherwise diagnose or require an explicit policy.

Nullable reference types are compile-time annotations, not runtime validation. Generated methods should not pretend they can prove input data meets annotations. Emit code whose annotations are sound and make runtime checks only where the declared mapping behavior requires them.

### Nested objects and collections

Represent nested mappings as calls to typed generated mapping methods, not as a reflective traversal engine or a general runtime mapping plan. Require an applicable mapping declaration for a nested type pair (or generate a helper only when that nested operation is unambiguous under documented rules). This keeps behavior discoverable and lets users inspect generated methods.

For collection mapping, support arrays and `List<T>` destinations first; optionally accept common read-only interfaces when the generated concrete result is clearly documented. Generate a simple loop and allocate one destination collection. Do not promise arbitrary `IEnumerable<T>`, immutable collection, span, dictionary, or custom collection support initially. Determine null, empty, and null-element behavior before implementing element conversion.

Collection mapping necessarily allocates the destination collection and mapped elements. Do not advertise zero allocation. Do not optimize with pooling or clever enumeration before benchmarks show a need. If an input is already assignable to the destination collection type and semantics permit reuse, make reuse an explicit rule rather than silently sharing mutable objects.

### Custom conversions and built-in conversions

Use a conservative built-in conversion set: identity/assignment, language-defined implicit conversions that preserve the intended type semantics, and explicitly specified nullable lifting. Avoid numeric narrowing, enum name/value conversion, parsing, culture-sensitive conversion, and `object` casts by default. These have failure or loss semantics that should be explicit.

Allow a mapping rule to name a public static conversion method on the mapper type (or an explicitly referenced method group if the chosen API supports it). Validate exact input/output compatibility and static accessibility at compile time; emit a direct call. Do not select conversions by global registration, name-only discovery, or “closest overload” heuristics. The generated code cannot catch or reinterpret exceptions from user conversion methods.

Enum conversion should be deferred or explicit: same enum type is ordinary assignment; different enum types need a named conversion or a future explicit policy. Numeric enum casts are not automatically safe.

### Generics, recursion, and object graphs

Support generic source/destination types only when the mapping declaration itself is a valid generic method/type and all emitted references remain accessible and compilable. This should be an explicit Phase 0/1 acceptance test, not a blanket promise for all open generic combinations. Diagnostics should identify unsupported generic shapes.

Distinguish recursive *type definitions* from runtime cyclic *object graphs*. A generated method can call itself for recursive type definitions, but naïve deep traversal may recurse forever for cyclic runtime values. The first release should not preserve object identity or detect cycles. Nested mapping should be shallow according to declared member structure; do not recursively traverse arbitrary references. If a declared recursive mapping would cause unbounded runtime recursion, document that it assumes acyclic input or reject unsupported cycles if they can be recognized statically. Do not add a per-call visited-object dictionary to the default path.

### Diagnostics

Diagnostics are a central product feature and deserve stable IDs and tests. Start with a compact, actionable set: invalid declaration/signature, inaccessible or unsupported member, destination construction failure/ambiguity, required target member unmapped, incompatible conversion, nullability risk, duplicate mapping rule, unsupported nested mapping, and unsupported collection shape.

Each error should point to the declaration or offending member and explain the supported remedy. Do not attempt to make every warning an error. In particular, warnings for potential data loss need clear policy and should not obscure true generation failures. Generated output tests are useful for stability, but compilation and diagnostics are the contract; avoid brittle full-string snapshots for every case.

## Runtime performance, dependencies, and AOT

For object mapping, generated methods should use direct member access and typed calls, with no runtime scanning, plan construction, expression compilation, or per-call reflection. Keep runtime helpers only when generated code genuinely benefits from them. The analyzer/generator should be an analyzer dependency and not a runtime dependency in consumer output.

Measure throughput and allocated bytes against equivalent hand-written code. Include flat, nested, and collection cases and report runtime, SDK, hardware, configuration, and distributions. A generated mapper will allocate destination objects and collections; benchmark results are evidence for particular workloads, not universal guarantees.

Use an AOT sample that actually publishes and runs with trimming enabled. Verify package references and generated code under the supported target frameworks. Avoid reflection and dynamic code in the normal path, but do not claim AOT support solely because the generator emits source.

## Database component assessment

### Boundary and engine

Keep database functionality out of `MicroMapper`. I recommend that the database package have its own materialisation engine because row materialisation has concerns absent from object mapping: column names and ordinals, missing/duplicate columns, `DBNull`, provider-specific field access, reader lifetime, streaming, and schema variation. Sharing a broad “mapping plan” would couple unrelated semantics and likely grow an abstraction that serves neither path well.

Share only narrow, proven primitives or semantic policy where they are genuinely identical—for example, an explicitly defined conversion method may be called by generated code in either area. Do not make the core depend on `DbDataReader`, and do not force the database package to depend on core merely to reuse internal machinery. A later shared package is justified only by repeated stable code and a clear dependency benefit.

### ADO.NET surface and generated/runtime options

Use `DbDataReader` as the provider-neutral materialisation boundary. It provides standard column metadata and typed value access while leaving provider implementations responsible for provider behavior. Do not start with `DbConnection` query helpers: connection ownership, transactions, command parameters, buffering, streaming, and cancellation are a separate product scope.

A practical database roadmap is:

- **First prototype:** a target-specific generated materialiser using a reader and explicit column-to-member rules. Resolve column ordinals once per result schema, then read rows with generated typed access. This avoids per-row name lookup and member reflection.
- **Dynamic schemas:** if actual users need them, evaluate an explicit runtime materialiser separately. A runtime reader can inspect column metadata without reflecting over target members only if the target shape is declared/generated. Reflection-based arbitrary target discovery has trimming/AOT costs and should not silently become the default.
- **Query execution:** decide separately after the materialiser spike. If included later, preserve caller connection/transaction ownership and expose clear streaming/buffering and cancellation semantics.

Because database schemas are often determined by SQL at runtime, compile-time source generation cannot verify that a query returns a particular shape unless schema metadata is available to the build. The generator can validate target members and explicit bindings, but the runtime must still handle absent/duplicate columns and `DBNull` according to a documented policy. A per-schema cache may improve repeated execution, but introduces concurrency, cache lifetime, and schema-key concerns; defer it until measurements justify it.

### Package name

Keep `MicroMapper.Dapper` provisional. It may be interpreted as a Dapper integration or compatibility package, despite the stated independent design. Prefer evaluating `MicroMapper.Data` for a broader optional data package or `MicroMapper.DataReader` for a narrow reader-materialisation package. Check package availability and naming before publication; the project name should describe MicroMapper functionality, not another product's identity.

## Recommended solution and package structure

Start with only the projects needed for the consumer experience:

```text
MicroMapper.sln
src/
  MicroMapper/                 # public attributes/contracts; tiny runtime if needed
  MicroMapper.Generator/       # Roslyn incremental generator; analyzer package
tests/
  MicroMapper.Generator.Tests/ # Roslyn compilation and diagnostic tests
  MicroMapper.Tests/           # consumer-level behavior tests, if distinct from generator harness
benchmarks/
  MicroMapper.Benchmarks/
samples/
  MicroMapper.Sample/
docs/
```

Avoid `MicroMapper.Abstractions` unless packaging experiments establish a real dependency advantage over putting attributes in `MicroMapper`. Avoid a separate integration-test project until package consumption cannot be validated by a small sample or test fixture. Add a database project only in Phase 4:

```text
src/MicroMapper.DataReader/    # or final neutral package name
tests/MicroMapper.DataReader.Tests/
benchmarks/MicroMapper.DataReader.Benchmarks/
```

Recommended dependencies:

- `MicroMapper`: no third-party runtime dependency.
- `MicroMapper.Generator`: Roslyn compiler APIs as build/analyzer dependencies; no runtime reference from generated consumer applications.
- Tests: test framework and Roslyn test harness only; keep test-only packages out of published runtime packages.
- Benchmarks: BenchmarkDotNet in the benchmark project only.
- Database package: .NET ADO.NET abstractions (`System.Data.Common`); no provider dependency in the base package. Provider-specific packages belong in optional integrations only when needed.

Target .NET 10 as proposed initially, but decide generator target framework and analyzer packaging separately from the runtime library TFM. Generator hosting compatibility often differs from the library's target; validate the supported SDK/IDE matrix before fixing the package contract.

## Proposed small public API

The following is a coherent candidate, not a claim that the exact names or signatures have been selected. Its design uses typed generated methods, explicit rename/conversion rules, and no global registry.

### Simple mapping

```csharp
[Mapper]
public static partial class CustomerMaps
{
    public static partial CustomerDto ToDto(Customer source);
}

CustomerDto dto = CustomerMaps.ToDto(customer);
```

Same-name, compatible members can be mapped by a documented default. A default should be strict: unmatched required target members produce a diagnostic, while constructor-owned or intentionally initialized members must be distinguishable.

### Renamed property

```csharp
[Mapper]
public static partial class CustomerMaps
{
    [MapProperty(nameof(Customer.Name), nameof(CustomerDto.DisplayName))]
    public static partial CustomerDto ToDto(Customer source);
}
```

This keeps mapping intent beside the operation and uses compiler-checked member names. Diagnostics still validate that the names belong to the method's source and destination.

### Nested object and collection

```csharp
[Mapper]
public static partial class OrderMaps
{
    public static partial AddressDto ToDto(Address source);

    public static partial OrderDto ToDto(Order source);
}
```

For an `OrderDto.Address`/`Order.Address` pair and compatible `List<LineDto>`/`IReadOnlyList<Line>` pair, generation can call the declared `Address` mapping and loop over line elements. Require explicit nullability compatibility. The exact supported destination collection set should begin with arrays and `List<T>`; interface targets are acceptable only when their concrete generated result is specified.

Nested mapping should be by a declared typed method or a tightly documented generated helper rule. It should not imply arbitrary graph traversal, cycle preservation, or mutation of existing destination objects.

### Custom conversion

```csharp
[Mapper]
public static partial class InvoiceMaps
{
    public static string FormatAmount(decimal amount) => amount.ToString("0.00");

    [MapProperty(nameof(Invoice.Amount), nameof(InvoiceDto.AmountText),
        Converter = nameof(FormatAmount))]
    public static partial InvoiceDto ToDto(Invoice source);
}
```

The generator validates the conversion method's accessibility and typed signature, then emits a direct call. Culture behavior belongs to the conversion method and should be explicit in its implementation. If method-name attributes prove too fragile, use a separate typed conversion declaration in the Phase 0 comparison rather than adding runtime conversion registration.

### Database row materialisation

Keep row APIs outside the core. A small future form could be:

```csharp
[RowMapper]
public static partial class ReportRows
{
    [Column(nameof(ReportRow.Id), "report_id")]
    public static partial ReportRow Read(DbDataReader reader);
}

while (await reader.ReadAsync(cancellationToken))
{
    ReportRow row = ReportRows.Read(reader);
}
```

This is only an API sketch. A materialiser must define when/how ordinals are resolved, behavior for missing and duplicate columns, `DBNull`, constructor-only types, provider value types, reader lifetime, and whether a bound reader/schema object is needed to avoid repeated metadata lookup. The `DbDataReader` overload should not secretly execute commands or own connections.

## Practical development roadmap

### Phase 0: Technical prototype

**Deliverables**

- Confirm available SDK conventions and create the smallest solution only after approval to implement.
- Compare one partial-method declaration with at most one alternative (for example an interface declaration) using a tiny end-to-end consumer.
- Prototype a flat assignment, one renamed property, one invalid mapping diagnostic, and analyzer package consumption.
- Decide where public attributes live, generator target/packaging approach, supported language/TFM baseline, and generated-code naming.
- Record the decision and rejected alternatives in an ADR.

**Acceptance criteria**

- A consumer compilation invokes a generated typed method successfully.
- Invalid source/destination or member rules produce a stable, located diagnostic.
- Generated source is deterministic, nullable-enabled, readable, and has no runtime reflection.
- Analyzer and runtime package references work using the intended package layout.
- The selected declaration can express mappings without global state or runtime registration.

### Phase 1: Basic mapping

**Deliverables**

- Public declaration and explicit rename rule finalized and XML documented.
- Same-name compatible scalar/property mapping.
- Defined destination construction model and unmapped-member behavior.
- Conservative conversions and nullable diagnostics.
- Tests for basic success/failure, constructor cases, nullable cases, and generated consumer use.
- Minimal runnable sample.

**Acceptance criteria**

- Flat mappings compile and produce expected values for supported types.
- Unsupported or ambiguous construction/conversion fails at build time with actionable diagnostics.
- Null behavior is documented and covered for source parameters and members.
- No unsupported behavior is silently defaulted or inferred.

### Phase 2: Nested objects and collections

**Deliverables**

- Typed nested mapping calls with explicit behavior when no nested mapping exists.
- Arrays and `List<T>` destinations; common interface destinations only if behavior is unambiguous.
- Element conversions, empty/null collection semantics, and nullable element rules.
- Tests for nested nulls, nested collections, null elements, recursive type definitions, and generic declarations in the supported subset.

**Acceptance criteria**

- Each supported shape has deterministic generated code and tested null semantics.
- Unsupported shapes fail with a specific diagnostic.
- Runtime cycles are explicitly unsupported/documented; no claim of object-identity preservation.
- Allocation behavior is measured, with no unsupported zero-allocation claim.

### Phase 3: Production readiness

**Deliverables**

- Stable diagnostic catalogue and regression coverage.
- Package/analyzer consumption test and documented supported SDK/IDE/TFM matrix.
- Trimmed and Native AOT sample publish/run validation.
- Benchmark suite against hand-written equivalents for flat, nested, and collection mappings.
- CI build/test/package validation, compatibility review, and complete user docs.

**Acceptance criteria**

- Full solution builds and relevant tests pass on documented configurations.
- Published sample runs under trimming/AOT without unexpected warnings or runtime code generation.
- Benchmarks are reproducible and published with environment and allocation data.
- Public API and behavior are reviewed for compatibility; no performance claim exceeds evidence.

### Phase 4: Database integration

**Deliverables**

- Reader-only prototype in an isolated optional project with a neutral package name selected.
- Explicit column binding and `DBNull`/missing/duplicate column semantics.
- Generated typed materialiser or evidence-backed alternative, plus reader lifetime and ordinal strategy.
- Tests with a lightweight test reader or test provider and benchmarks against handwritten `DbDataReader` code.
- Separate decision on whether query execution is in scope; defer it by default.

**Acceptance criteria**

- Core package has no database dependency and database package is optional.
- Repeated-row materialisation behavior, schema validation timing, and allocations are measured.
- Any runtime fallback is explicitly opt-in, separately packaged or clearly scoped, and its AOT/trimming limitations are tested and documented.
- Query execution, if pursued, has explicit connection/transaction ownership, buffering/streaming, and cancellation semantics.

## Priority decisions before implementation

1. Choose and prototype one mapper declaration model and settle attribute/package placement.
2. Define source-null, member-null, collection-null, and null-element behavior.
3. Define required/unmapped destination members and supported construction rules.
4. Select the supported conversion set and custom converter signature.
5. Scope generic mapping and recursive type support; explicitly defer runtime cycle tracking.
6. Define supported .NET SDK, library TFM, generator host TFM, and language versions.
7. Keep database work reader-only until the core API and materialiser spike establish a concrete need.

## Conclusion

Proceed with an incremental source generator and generated ordinary C# as the core path, but gate public API commitment on a minimal consumer prototype. Keep the core small and reflection-free, with explicit typed declarations and conservative behavior. Give data-reader materialisation a separate engine and package, starting with `DbDataReader` and no query execution layer. The architecture is promising; correctness depends on resolving nullability, construction, nested graph, conversion, and schema rules before broad feature work begins.

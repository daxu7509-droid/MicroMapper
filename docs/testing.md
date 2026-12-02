# Testing strategy

## 1. Test layers

### Unit tests
Test internal mapping-model construction, conversion selection, nullability analysis, and diagnostic creation.

### Generator tests
Compile small consumer snippets with the generator attached. Assert generated code compiles and diagnostics are correct.

The initial generator test project is `tests/MicroMapper.Generator.Tests`. Keep tests focused on observable generated output, successful consumer compilation, and diagnostic IDs/messages/locations. Test-only packages must remain isolated from published runtime packages.

### Integration tests
Use a separate consumer project to validate package/analyzer references and actual generated mapper usage.

### Compatibility tests
Build with supported SDK/language configurations and test trimming/AOT sample publishing as the project matures.

### Benchmarks
Keep performance benchmarks separate from correctness tests.

## 2. Required test matrix

- Simple scalar properties.
- Different source/destination member names.
- Nullable to nullable.
- Nullable to non-nullable.
- Non-nullable to nullable.
- Null source object, if supported by the API.
- Nested object.
- Null nested object.
- Array and list mapping.
- Empty and null collections.
- Null collection elements.
- Enum conversions.
- Custom conversions.
- Constructor mapping.
- Read-only and init-only members.
- Missing and ambiguous members.
- Unsupported types.
- Generic types.
- Recursive type definitions.
- Multiple mappers in one compilation.

## 3. Quality gates

Before merging a feature:
- Full solution builds.
- Relevant tests pass.
- New diagnostics have tests.
- Public API is documented.
- Samples compile.
- No unexplained analyzer warnings.
- Benchmarks are added when performance-sensitive behaviour changes.

## 4. Test naming

Use names that express scenario and expected behaviour, for example:

`MapsNullableSourceToNullableDestination`
`ReportsDiagnosticWhenDestinationCannotBeConstructed`
`MapsNestedCollectionElements`

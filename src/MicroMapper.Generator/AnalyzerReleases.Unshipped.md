; Unshipped analyzer release ; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
MM001 | MicroMapper | Error | Invalid mapping method declaration.
MM002 | MicroMapper | Error | Destination type has no unique supported constructor.
MM003 | MicroMapper | Error | Writable destination property is not mapped or ignored.
MM004 | MicroMapper | Error | Source and destination member types are incompatible.
MM005 | MicroMapper | Error | Nullable source cannot flow to a non-null destination.
MM006 | MicroMapper | Error | Mapping member rule is invalid or conflicts.
MM007 | MicroMapper | Error | Mapper declaration shape is unsupported.

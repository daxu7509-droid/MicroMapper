# Data access and MicroMapper.Dapper direction

## 1. Package boundary

Database functionality is a possible second product layer, not part of the core mapping package.

Tentative package: `MicroMapper.Dapper`.

The package name is provisional and must be reviewed for naming, package availability, and potential confusion before publication.

## 2. Product goal

Provide efficient, type-safe materialisation of database results into application types, with a familiar ADO.NET foundation and a design consistent with MicroMapper's compile-time philosophy.

## 3. Scope boundary

Core MicroMapper:
- Object-to-object mapping.
- No SQL.
- No database connections.
- No database provider dependencies.

MicroMapper.Dapper:
- Query execution helpers, if justified.
- Command execution helpers, if justified.
- Database row to object materialisation.
- Async APIs and cancellation.
- Parameter handling only within a clearly defined scope.
- Optional integration with generated mapping metadata/code.

## 4. Design direction

Prefer provider-neutral ADO.NET abstractions such as `DbConnection`, `DbCommand`, and `DbDataReader` at the public boundary where practical.

Investigate two separate capabilities:
1. Row materialisation: convert a data reader row into a target object efficiently.
2. Query execution: execute SQL and return materialised results.

Do not assume both must be shipped together. Materialisation may be useful independently.

## 5. Compile-time and runtime trade-offs

Explore generated materialisers for known result types and schemas. Database result schemas can be dynamic, so compile-time generation may not cover every query. Any runtime fallback must be an explicit, separately evaluated design with measured costs and documented limitations.

Avoid building a general ORM:
- No change tracking in the initial scope.
- No migrations.
- No relationship management.
- No LINQ-to-SQL translator.
- No provider-specific SQL dialect layer unless a concrete need emerges.

## 6. API exploration questions

- Should query APIs accept `DbConnection` or an abstraction?
- Who owns opening and closing connections?
- How are transactions and command timeouts supplied?
- How are parameters represented?
- How are buffered and streaming results distinguished?
- How does cancellation flow?
- How are duplicate column names resolved?
- What happens when a column is absent or null?
- How are constructor parameters populated?
- How are enums, nullable types, and custom conversions handled?
- How are dynamic SQL result shapes supported?

Do not finalise public API syntax until a small prototype and usage examples exist.

## 7. First database milestone

After core mapping is stable, build a spike that:
- Accepts a `DbDataReader`.
- Materialises a simple DTO.
- Handles column-name matching and DBNull.
- Supports common scalar types.
- Has async query iteration with cancellation only if query execution is in scope.
- Benchmarks against hand-written reader code and an established library using equivalent semantics.

Keep this work in its own project and package.

# API design principles

## 1. API goals

The public API should be:
- Explicit: mapping operations are visible in source.
- Small: avoid configuration surface without demonstrated need.
- Type-safe: invalid source/destination combinations should fail at compile time.
- Discoverable: IDE navigation should lead to declarations and generated implementation.
- Stable: avoid speculative overloads and hidden defaults.

## 2. Avoid API imitation

Do not copy another mapper's distinctive API patterns, naming, configuration model, extension-method surface, fluent profile model, or internal abstractions. Common .NET conventions are not owned by any one library, but MicroMapper should still have its own coherent design.

In particular, do not automatically introduce:
- Global `CreateMap`-style registration.
- A global mapper singleton.
- Runtime `Map<TDestination>(object source)` as the central abstraction.
- Profile scanning and assembly-wide discovery.
- Runtime expression-tree compilation as the default execution engine.

These are design exclusions for the initial direction, not legal conclusions about other products.

## 3. Illustrative declaration

The following is a discussion example, not a frozen contract:

```csharp
[GenerateMapping]
public partial class OrderMapper
{
    public partial OrderSummary ToSummary(Order source);
}
```

Possible generated implementation:

```csharp
public partial class OrderMapper
{
    public partial OrderSummary ToSummary(Order source)
    {
        return new OrderSummary
        {
            Id = source.Id,
            Reference = source.Reference,
            Total = source.Total
        };
    }
}
```

The generator should emit normal C# and should not require runtime registration.

## 4. Explicit member rules

When names or types differ, developers need an explicit mechanism. Prototype alternatives such as:
- Attribute on a destination member.
- A mapping declaration with named source-member selectors.
- A custom conversion method referenced by the mapping declaration.

Choose the approach that produces the clearest diagnostics and least surprising code. Do not add all alternatives in the first version.

## 5. Mapping direction

Treat source-to-destination and destination-to-source as separate mapping declarations initially. Do not assume reverse mapping is safe: destination-only values, lossy conversions, and different construction rules make automatic reversal ambiguous.

## 6. Null semantics

Document the behaviour of:
- Null source reference.
- Nullable source member to non-nullable destination member.
- Non-nullable source member to nullable destination member.
- Null nested object.
- Null collection.
- Null collection elements.

Do not silently substitute defaults unless the developer explicitly selects that behaviour or the rule is unambiguous and documented.

## 7. Collection semantics

Specify:
- Whether a new destination collection is created.
- Whether null source collections remain null or become empty.
- How null elements are handled.
- Which concrete collection types can be constructed.
- Whether arrays, `List<T>`, interfaces, and read-only collections are supported.

Start with arrays and common list/interface cases. Reject unsupported targets with diagnostics rather than generating surprising behaviour.

## 8. Public API review checklist

Before adding a public API, answer:
1. What real use case requires it?
2. Can the existing declaration model express it?
3. Is behaviour deterministic and documented?
4. Can errors be reported at compile time?
5. Does it compromise AOT or trimming?
6. Is it distinct and coherent with MicroMapper's design?
7. Can it be tested without a database or external service?

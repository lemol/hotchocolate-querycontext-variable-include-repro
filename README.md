# QueryContext selector drops fields gated by a *variable* `@include` / `@skip`

Minimal reproduction for a regression in the `QueryContext<T>` projection selector.

[#9066](https://github.com/ChilliCream/graphql-platform/issues/9066) / [PR #9135](https://github.com/ChilliCream/graphql-platform/pull/9135)
made the selector respect `@include` / `@skip` — but only for **literal** directive
values. When the directive condition is a **variable**, the field is dropped from the
selector regardless of the variable's runtime value, so it comes back as the CLR default
(here `null`) even though the field is included in the response shape.

## Run

```bash
dotnet run
```

## Expected vs actual

The single source row always has `Name = "real-value-from-source"`. Output:

| # | Selection | Expected `name` | Actual `name` |
|---|-----------|-----------------|---------------|
| A | `name` (unconditional)        | `real-value-from-source` | `real-value-from-source` ✅ |
| B | `name @include(if: true)`     | `real-value-from-source` | `real-value-from-source` ✅ |
| C | `name @include(if: $v)` `$v=true`  | `real-value-from-source` | **`null`** ❌ |
| D | `name @skip(if: false)`       | `real-value-from-source` | `real-value-from-source` ✅ |
| E | `name @skip(if: $v)` `$v=false`    | `real-value-from-source` | **`null`** ❌ |

Cases C and E request the field be **kept**, yet it is missing from the projection.

## Environment

- Reproduced on **HotChocolate 16.1.3** (latest stable) and **16.1.4-p.3** (preview).
- No database required — the resolver applies the `QueryContext` selector to an
  in-memory `IQueryable` via `.With(context)`, so the bug is isolated to selector
  construction.

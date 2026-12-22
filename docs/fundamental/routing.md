---
title: Routing
last_reviewed: 2026-12-22
code_globs:
  - src/Trivium/Routing/**
  - src/Trivium/Dispatch/**
  - tests/Trivium.Tests/Scenarios/Core/Routing/**
---

# Routing

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Architecture](architecture.md) · [Handlers](handlers.md) · [Generator](generator.md) ·
[Diagnostics](../reference/diagnostics.md) · [Telegram coverage](../reference/telegram-coverage.md) ·
[Docs index](../README.md)

These rules are the contract; the tests follow them.

## Route model

Routes are immutable descriptors created at startup and held in a `TriviumRouteTable`.

| Type                     | Purpose                                                                                          |
| ------------------------ | ------------------------------------------------------------------------------------------------ |
| `Route`                  | Base descriptor: `Id`, optional `Name`, `Bots`, `Tags` and `Guards`                              |
| `TemplateRoute`          | Base for text-matching routes: `Text`, `IgnoreCase`, parsed `Parameters`                         |
| `MessageRoute`           | Text route for one of the seven message kinds (`Message`, edited, channel post, business, guest) |
| `CallbackQueryRoute`     | Text route for callback queries; segments are `:`-separated                                      |
| `WidgetQueryRoute`       | Text route for widget queries; segments are `:`-separated                                        |
| `SharedWidgetQueryRoute` | Text route for shared-widget queries; segments are `:`-separated                                 |
| `InlineQueryRoute`       | Text route for inline queries; segments are whitespace-separated                                 |
| `DefaultRoute`           | Answers one update kind when no template matches                                                 |
| `FallbackRoute`          | The single catch-all route when no kind-specific route matches                                   |

Invalid combinations are not expressible: a fallback cannot carry text, and a route without text cannot claim
`IgnoreCase`. `Bots` is empty for routes that serve every bot; `Tags` and `Name` are descriptive metadata.

## Templates

- A template is a list of segments: whitespace-separated for message and inline routes, `:`-separated for callback,
  widget-query and shared-widget-query routes. Whitespace splitting drops empty entries; an empty `:` segment is
  rejected.
- A segment is either literal text or one `{name}` capture. A capture must occupy a whole segment, so
  `menu:{section}:{action}`, `date:select:{date}` and `/move {direction} {steps}` work while `item-{id}` is rejected.
- A capture name is non-empty and contains letters, digits or `_`; repeated names are rejected.
- A template needs at least one literal segment.
- Byte-for-byte matching is ordinal and case-sensitive by default; `IgnoreCase` is per route.
- Routing input is the update kind's text field: message text, inline query text, callback query data or widget query
  data. Captions and other media fields are payload, not routing input.

## Matching precedence

1. Update kind must match the route's kind.
2. An exact template match — every segment literal and compared — wins over any template that captures or leaves
   arguments.
3. Otherwise the most specific matching template wins: more literal segments, then more literal characters, then more
   segments. Ties in specificity are rejected at startup.
4. A message template matches a prefix of the segments; the remainder becomes `CommandArguments`. Callback and
   widget-query templates must consume every segment.
5. The kind's `DefaultRoute` runs when no template matches.
6. The table's `FallbackRoute` catches any kind with no other match; `UpdateKind.Unknown` only matches a fallback.
7. No match returns `null` from the matcher and is acknowledged by the transport without invoking a handler.

Command mention normalization: `/start@MyBot` matches `/start` when the mention is this bot's username,
case-insensitively. Any other mention matches nothing — including any mention when no username is configured, because
it cannot be verified. Matching is whole-segment, so `/start` does not match `/startle` or `/start.`; the argument tail
is trimmed.

## Arguments and parameters

```text
Route:   /move {direction} {steps}
Update:  /move@MyBot   north 3 now
Match:   template (mention normalized)
Params:  direction = north, steps = 3
Args:    "now"   (trimmed remainder)
```

Captures land in `RouteParameters`, addressable by the names written in the template. The remainder lands in
`CommandArguments`: `Raw` is the trimmed tail, `Values` is a quote-aware token list, `TryGet<T>(index, out value)`
parses a token, and `IsEmpty` reports an empty tail. Neither throws on malformed input: `TryGet` returns `false`, and an
unbalanced quote runs to the end of the tail.

On callback and widget query routes, parameters come from `ctx.Parameters` and the template consumes the whole data
string. A version prefix such as `v1:menu:{section}` is an application convention; Trivium adds no payload codec or
version field.

## Route table validation

`TriviumRouteTable.Create` assigns sequential `RouteId` values in declaration order and validates the table before any
transport starts:

- Two routes that can match the same text for overlapping bot scopes are rejected. This covers duplicate templates,
  templates that differ only in capture names, and overlapping shapes with equal specificity.
- A second default for the same kind and overlapping bot scope is rejected.
- A second fallback with overlapping bot scope is rejected.
- A route scoped to an empty bot name is rejected.
- A route with no generated handler, or scoped to a bot not configured in `AddTrivium`, fails at startup.

The table is data: it is the compilation target of the generator and the type `Trivium.Testing` populates for tests. It
is not a second route-authoring API. Startup validation does not mutate the table after creation.

## Guards and middleware

`IUpdateGuard` answers whether a route may run. A guard receives the `TriviumContext` and cancellation token and returns
`GuardResult.Allow` or `GuardResult.Deny(reason)`. A denial stops the update: no route handler runs, no fallback route
runs, and the dispatcher returns `DispatchResult.Dispatched` so the transport acknowledges it.

Guard sources:

1. **Global guards** — `IUpdateGuard` services registered in DI, evaluated in registration order.
2. **Route guards** — guard attributes on the handler class and method. A guard attribute is an attribute class that
   implements `IUpdateGuard`; the generator instantiates it into `Route.Guards` (class attributes first, then method
   attributes).

`IUpdateMiddleware` wraps the handler:

```csharp
public interface IUpdateMiddleware
{
    ValueTask InvokeAsync(TriviumContext ctx, UpdatePipeline pipeline);
}
```

Middleware is registered as `IUpdateMiddleware` services in DI and runs in registration order; `Trivium.Hosting` inserts
its update log scope as the outermost middleware. Middleware may short-circuit by not calling `pipeline`. Guards run
before middleware, so a denial cannot be bypassed by middleware ordering. A guard or middleware exception is reported to
the configured error handler and returns `DispatchResult.Failed`.

A guard attribute on a controller class applies to each route on that controller via `Route.Guards`.

Authorization is application-defined: Trivium evaluates guards but ships no role or permission model. Read your own
principal from your store, decide, and return `GuardResult.Deny(reason)`.

Why guards are not ordinary middleware: a guard is a declarative predicate attached to a route that answers one
question — may this route run? Evaluating it before the middleware pipeline gives denial one tested meaning and prevents
an implementation from accidentally calling `next` after a denial.

## Performance

The matcher's no-match path is allocation-free. `RouteMatcherAllocationTests` measures zero bytes per lookup for an
empty table, unscoped routes, parameterized templates and routes scoped to another bot. Candidate enumeration uses
indexed loops and scope checks avoid LINQ closures; captures are allocated only after a complete template match.

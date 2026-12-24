# Trivium PostgreSQL sample

A reference webhook bot that owns its PostgreSQL schema, migration, Dapper repository and state guard. Everything in
this folder is application code: Trivium ships no schema, repository, migrator or state API.

## What it demonstrates

- Forward-only SQL migrations in `Persistence/Migrations/`, applied by DbUp with a PostgreSQL advisory lock.
- `ConversationStateRepository` using Dapper and explicit SQL for get, upsert, compare-and-swap, delete,
  exists and purge.
- Typed payloads with `System.Text.Json`, plus raw `JsonDocument` overloads.
- `RequireStateAttribute` as an ordinary `IUpdateGuard` route guard: the guarded `/continue` route is denied until the
  named flow exists.
- The PostgreSQL schema and migration run as a one-shot resource before the bot.

## Schema ownership

`Persistence/Migrations/0001_conversation_state.sql` creates:

```sql
CREATE SCHEMA IF NOT EXISTS app;

CREATE TABLE app.conversation_states
(
    bot_id bigint NOT NULL,
    user_id bigint NOT NULL,
    chat_id bigint NOT NULL,
    state_key text NOT NULL,
    payload jsonb NOT NULL,
    version bigint NOT NULL,
    created_at timestamptz NOT NULL,
    updated_at timestamptz NOT NULL,
    PRIMARY KEY (bot_id, user_id, chat_id, state_key)
);

CREATE INDEX ix_conversation_states_updated_at ON app.conversation_states (updated_at);
```

The sample owns this SQL. The scripts are copied beside the app, not embedded in a framework package, and there is no
framework migrator.

- **Forward-only:** never edit a script that has run in production. Add the next numbered script and ship a new
  migration job.
- **Journal table:** DbUp records applied scripts in `public.schemaversions`. Do not delete or rewrite rows by hand.
- **Advisory lock:** `DatabaseMigrator` takes `pg_advisory_lock` on a dedicated connection before DbUp runs and
  releases it when the migration finishes or the connection closes, so two migration jobs do not race.
- **Idempotent:** a second run finds no pending scripts and exits successfully.

## Migrating

With Aspire, the AppHost runs `postgres-sample-migrate` (the sample with `--migrate`) as a one-shot resource after
PostgreSQL is ready. The bot waits for that resource to complete before starting.

Outside Aspire, provide the connection string through configuration. There are no secrets in code:

```bash
ConnectionStrings__trivium="Host=localhost;Port=5432;Database=trivium;Username=postgres;Password=postgres" \
  dotnet run --project samples/Trivium.Sample.Postgres -- --migrate
```

or pass it as a command-line configuration value:

```bash
dotnet run --project samples/Trivium.Sample.Postgres -- \
  --migrate \
  --ConnectionStrings:trivium="Host=localhost;Port=5432;Database=trivium;Username=postgres;Password=postgres"
```

`--migrate` streams structured JSON logs, returns exit code `0` when the database is up to date (including a no-op
run), returns `1` when the connection string is missing or the upgrade fails, and stops without starting an HTTP
server.

### Production runbook

1. Take a backup according to your normal PostgreSQL policy before the first application of a release.
2. Run the migration as a one-shot job or init container with the production connection string; do not run it as part
   of every bot replica.
3. Require exit code `0` before rolling the bot deployment. A non-zero exit stops the rollout and leaves the database
   untouched or partially applied according to the failing script's transaction.
4. Watch the structured logs for the applied script count and the DbUp upgrade log.
5. Roll forward with a new numbered script; do not roll back by editing migration history. Restore a backup only as an
   explicit disaster-recovery decision.

## Running the bot

With Aspire:

```bash
aspire run --project samples/Trivium.AppHost
```

The AppHost starts ephemeral PostgreSQL and Redis containers (no persisted volumes), runs the PostgreSQL migration job,
and starts the PostgreSQL and Redis sample services with connection strings injected as references. This sample uses
PostgreSQL only; the Redis sample is documented separately.

Without Aspire and without PostgreSQL configured:

```bash
dotnet run --project samples/Trivium.Sample.Postgres
```

The host starts with the local placeholder Telegram token and secret. Stateless routes work; stateful routes require
PostgreSQL and fail resolution when it is not configured.

To exercise state outside Aspire:

```bash
ConnectionStrings__trivium="Host=localhost;Port=5432;Database=trivium;Username=postgres;Password=postgres" \
Telegram__Token="100:local-token" \
Telegram__WebhookSecret="local-webhook-secret" \
  dotnet run --project samples/Trivium.Sample.Postgres
```

The connection strings stay in configuration and are never logged.

## Commands

The sample bot uses the webhook transport with local Development defaults (`100:local-token`,
`local-webhook-secret`, `postgres_sample_bot`).

| Command     | Behaviour                                                                 |
| ----------- | ------------------------------------------------------------------------- |
| `/start`    | Stateless greeting.                                                       |
| `/noop`     | Accepts an update without calling Telegram; useful for local curl tests.  |
| `/begin`    | Upserts the chat-scoped `onboarding` flow and starts at version 1.        |
| `/continue` | Guarded by `[RequireState("onboarding")]`; increments the flow's version. |
| `/cancel`   | Deletes the chat-scoped `onboarding` flow.                                |
| `/profile`  | Upserts a user-global flow (`ChatId = null`, stored as `chat_id = 0`).    |

`ConversationStateKey` includes `bot_id`, `user_id`, `chat_id` and `state_key`:

- a non-null `ChatId` scopes a flow to a chat or topic;
- `ChatId = null` stores a user-global flow as `chat_id = 0`;
- distinct `state_key` values allow parallel flows for the same user and chat.

## State repository

`ConversationStateRepository` methods take a `ConversationStateKey` and a cancellation token:

- `FindAsync` / `FindRawAsync`: find a typed `FlowState` payload as JSON, or a raw `JsonDocument`.
- `UpsertAsync` / `UpsertRawAsync`: insert at version 1 or replace and increment `version`, setting `updated_at`
  from the injected `TimeProvider`.
- `CompareAndSwapAsync` / `CompareAndSwapRawAsync`: update only when the current `version` equals the expected
  version; return `ConversationStateRepository.UpdateResult<TState>` with `Updated = false` and `State = null` when
  another writer won.
- `DeleteAsync`, `ExistsAsync` and `PurgeAsync`: delete one flow, check a flow, or delete all rows older than a cutoff
  by `updated_at`.

A compare-and-swap race is handled by the database `WHERE version = @ExpectedVersion`; the caller checks
`Updated` and reloads before deciding what to do on a conflict.

### Retention

There is no automatic expiry. The sample provides `PurgeAsync(olderThan)` and leaves the retention decision to the
application. A scheduled job can call the same query, for example:

```sql
DELETE FROM app.conversation_states
WHERE updated_at < now() - interval '30 days';
```

Choose the cutoff for your product's conversations and indexes; the index on `updated_at` keeps the purge cheap. The
stored columns contain only the flow partition key (`bot_id`, `user_id`, `chat_id`, `state_key`), minimal payload fields
(`step`, `status`) and timestamps; the full retention policy and deletion paths are documented in the
[security reference](../../docs/reference/security.md).

## State guard

`RequireStateAttribute` implements `IUpdateGuard` and is attached to routes by the generator:

```csharp
[MessageCommand("/continue")]
[RequireState("onboarding")]
public static async Task ContinueAsync(TriviumContext ctx, CancellationToken ct)
{
    // runs only when the flow row exists for this bot, user and chat
}
```

The guard reads the same key as the handler. When the flow is missing, the default denied behaviour stops the route
without falling through; `/continue` therefore needs `/begin` first.

## Tests

`tests/Trivium.Sample.Tests` starts the Aspire AppHost, clones a migrated template database per test, and covers:

- empty database migration, a second no-op run, schema/index/column assertions, and the `--migrate` command path;
- typed and raw JSON round-trips, compare-and-swap races, parallel flows, chat scoping, purge by `updated_at` and
  cancellation;
- the `RequireState` guard denying until the flow exists;
- the PostgreSQL sample resource starting and serving `/health` through the AppHost.

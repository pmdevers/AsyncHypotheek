# ADR 0002: Event-driven aggregate flow

- Status: Accepted
- Date: 2026-12-20

## Context
Services own their data and communicate only through Kafka (ADR 0001). Writes
must be decoupled from processing and from read-side delivery.

## Decision
1. A POST handler validates the request, produces an event to `<x>-events` and
   returns 202 Accepted. Acceptance does not mean processing has completed.
2. An `[AggregateProjector<TId, TState>]` applies the event, writes the state
   topic `<x>s` and publishes failures to `<x>-errors`.
3. A state-topic consumer publishes to `EventChannel<T>`, which feeds the SSE
   `/realtime` endpoint.
4. GET handlers read the persisted state from the database.

Topic names (`*-events`, `*`, `*-errors`) are `const string` members of the
projector. Events and state are immutable `sealed record`s. `Apply(key, current,
event)` returns `ApplyResults<T>`; use `.Fail(...)` for invalid input and
duplicates.

When a handler needs record metadata, it can also accept `KafkaContext`.
For example, the legacy `DossierProjector` uses the `DossierCreated` record's
partition and offset to derive a dossier number that stays stable on replay.

## Consequences
- Eventual consistency: a GET may return 404 until projection completes.
- Consumers must tolerate duplicates and reordering.
- Topic, key and value schemas are compatibility-sensitive contracts.
- Changes to routes, topics, consumers or projectors update the service's `src/<Project>/FlowChart.md`.

Reference: `src/AsyncHypotheek.FinancielePositie/Features/Leningdelen/`.

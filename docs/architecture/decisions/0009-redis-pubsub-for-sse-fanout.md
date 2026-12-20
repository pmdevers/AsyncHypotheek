# ADR 0009: Redis pub/sub for SSE fan-out

- Status: Accepted
- Date: 2026-12-20

## Context

`EventChannel<T>` was an in-memory singleton. With multiple instances of a
service, Kafka consumer-group partitioning delivers each state event to only one
instance, so SSE clients on the other instances missed updates.

## Decision

- `EventChannel<T>` (in `AsyncHypotheek.Shared`) publishes serialized events to
  Redis pub/sub (`<prefix>:<type full name>`) through `IEventTransport`
  (`RedisEventTransport`). Every instance subscribes and feeds its local SSE
  subscribers. Kafka consumers still publish once per message.
- Services call `AddEventChannels(configuration, converters)`; the Redis
  connection string is `ConnectionStrings:Redis` and is connected lazily.
- Redis is infrastructure access, not service-to-service HTTP (ADR 0001).
- The per-service copies of `EventChannel` were removed.

## Consequences

- Delivery is at-most-once: no replay, no `Last-Event-ID` support; events are
  lost while an instance's Redis subscription is down or a subscriber buffer
  (100, drop oldest) overflows. SSE clients should refetch state on reconnect.
- Services that publish or stream events need Redis in the AppHost
  (`async-hypotheek` and `financiele-positie` now reference it).
- Payloads are serialized as JSON with the service's value-object converters.

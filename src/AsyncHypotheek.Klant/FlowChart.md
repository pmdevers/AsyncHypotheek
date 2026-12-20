# Klant: HTTP endpoints and Kafka consumers

Routes and consumers registered by `Configuration/MiddlewareConfig.cs` and
`Features/Users/Feature.cs`. Kafka processing is asynchronous.

```mermaid
flowchart LR
    Client["HTTP client"]

    UState@{ shape: h-cyl, label: "users" }
    UConsumer["users stream consumer"]
    UChannelConsumer["users channel consumer"]
    UChannel["EventChannel&lt;User&gt;"]
    UCache[("Redis user repository")]
    UGet["GET /api/users/{userId}"]
    URealtime["GET /api/users/{userId}/realtime (SSE)"]

    UState --> UConsumer --> UCache
    UState --> UChannelConsumer --> UChannel -->|"filter by userId"| URealtime
    UGet --> UCache
    Client --> UGet & URealtime
```

- `users` is produced by the Security service's `UserProjector`.
- Other HTTP handling: `/ready`, `/startup`, `/liveness` (any method),
  `antiforgery` token handling via `MapAntiForgery()`, and embedded UI static
  files with an index.html fallback via `MapUI()`. OpenAPI and Scalar
  (`/openapi`) are mapped only in development or testing.
- SSE channels buffer at most 100 messages per subscriber and drop the oldest
- `EventChannel<T>` broadcasts through Redis pub/sub (`ConnectionStrings:Redis`), so every service instance delivers every event to its SSE clients; delivery is at-most-once.
  messages when full; SSE is not a durable history.

# Adviseur: HTTP endpoints and Kafka consumers

Routes and consumers registered by `Configuration/MiddlewareConfig.cs`,
`Features/Users/Feature.cs`, `Features/AntiForgery/Feature.cs` and
`Features/Version/Feature.cs`. Kafka processing is asynchronous; an accepted
HTTP request does not mean projection has completed.

```mermaid
flowchart LR
    Client["HTTP client"]

    subgraph Users["Users"]
        UCreate["POST /api/users/"]
        UChange["POST /api/users/{userId}/change-username"]
        UGet["GET /api/users/{UserId}"]
        UStream["GET /api/users/stream (SSE)"]
        UStreamId["GET /api/users/stream/{userId} (SSE)"]
        UEvents@{ shape: h-cyl, label: "user-events" }
        UState@{ shape: h-cyl, label: "users" }
        UStoreConsumer["StoreUsers.HandleAsync (consumer)"]
        UChannelConsumer["users channel consumer"]
        UChannel["EventChannel&lt;User&gt;"]
        URedis[("Redis user repository")]

        UCreate -->|"UserCreated"| UEvents
        UChange -->|"UserNameChanged"| UEvents
        UState --> UStoreConsumer --> URedis
        UState --> UChannelConsumer --> UChannel --> UStream
        UChannel -->|"filter by userId"| UStreamId
        UGet --> URedis
    end

    Client --> UCreate & UChange & UGet & UStream & UStreamId
```

- `user-events` is consumed by the Security service's `UserProjector`, which
  produces `users`.
- Other HTTP handling: `GET /antiforgery/token`, `GET /version`, and health
  checks at `/ready`, `/startup`, and `/liveness` (any method), and embedded UI
  static files with an index.html fallback via `MapUI()` (ADR 0008). OpenAPI and
  Scalar (`/openapi`) are mapped only in development or testing.
- Registering a user hashes the password before the event is produced.
- No consumer is registered for `user-errors`.
- SSE channels buffer at most 100 messages per subscriber and drop the oldest
- `EventChannel<T>` broadcasts through Redis pub/sub (`ConnectionStrings:Redis`), so every service instance delivers every event to its SSE clients; delivery is at-most-once.
  messages when full; SSE is not a durable history.

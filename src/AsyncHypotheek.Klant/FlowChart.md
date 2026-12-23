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
    UGet["GET /klant/api/users/{userId}"]
    URealtime["GET /klant/api/users/{userId}/realtime (SSE)"]
    UI["GET /klant and subpaths: embedded UI"]

    Client --> UGet & URealtime & UI
    UGet --> UCache --> UConsumer --> UState
    URealtime -->|"filter by userId"| UChannel --> UChannelConsumer --> UState
```

- `users` is produced by the Security service's `UserProjector`.
- Known gap: `users` now holds Adviseur and Klant users under the key
  `<domain>:<email>` with `SubjectId` and an optional `PasswordHash`. This consumer
  still expects the old shape (key `Email`, required `PasswordHash`) and will fail
  on those messages. Klant provisioning and removal of the app-local user are a
  separate ticket.
- Other HTTP handling: `/ready`, `/startup`, `/liveness` (any method),
  `/klant/antiforgery` token handling via `MapAntiForgery("/klant")`, and embedded UI static
  files with an index.html fallback under `/klant` via `MapUI("/klant")`. OpenAPI and Scalar
  (`/openapi`) are mapped only in development or testing.
- SSE channels buffer at most 100 messages per subscriber and drop the oldest
- `EventChannel<T>` broadcasts through Redis pub/sub (`ConnectionStrings:Redis`), so every service instance delivers every event to its SSE clients; delivery is at-most-once.
  messages when full; SSE is not a durable history.

## Planned: KlantProfiel from `user-rollen` (not implemented)

Per [ADR 0013](../../docs/architecture/decisions/0013-gebruikers-rollen-en-profielen.md).
The `users` consumer, stub `User` and `PasswordHash` are removed.

```mermaid
flowchart LR
    Rollen@{ shape: h-cyl, label: "user-rollen" }
    Consumer["user-rollen consumer (role Klant only)"]
    Profiel[("KlantProfiel keyed by KlantId = SubjectId")]
    Rollen --> Consumer -->|"upsert / deactivate (Actief=false)"| Profiel
```

- Role present: create or reactivate; absent: deactivate, never delete. Shared
  fields (`Email`, `Voornaam`, `Achternaam`) are overwritten from each snapshot.
- Klant resolves "my" dossiers through `Hypotheekgever.KlantSubjectId`.

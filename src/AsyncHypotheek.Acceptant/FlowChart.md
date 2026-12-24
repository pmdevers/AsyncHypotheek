# Acceptant: HTTP endpoints and Kafka consumers

Health checks, the embedded UI (`MapUI("/acceptant")`, ADR 0008) and, in development or
testing, OpenAPI/Scalar are mapped by `Configuration/MiddlewareConfig.cs`. The only
Kafka consumer is the `user-rollen` profile consumer (below).

```mermaid
flowchart LR
    Client["HTTP client"]
    Health["GET /ready, /startup, /liveness"]
    UI["GET /acceptant and subpaths: embedded UI"]
    Client --> Health & UI
```

- The stub `User`, `PasswordHash` and the `/acceptant/api/users` routes are removed.
- OpenAPI (`GET /openapi/{documentName}.json`) and Scalar (`/openapi`) are
  mapped only in development or testing.

## AcceptantProfiel from `user-rollen`

Per [ADR 0013](../../docs/architecture/decisions/0013-gebruikers-rollen-en-profielen.md);
registered by `Features/Profielen/Feature.cs`.

```mermaid
flowchart LR
    Rollen@{ shape: h-cyl, label: "user-rollen (compacted)" }
    Consumer["AcceptantProfielConsumer (role Acceptant only)"]
    Profiel[("AcceptantProfiel in Redis, keyed by AcceptantId = SubjectId")]
    Rollen --> Consumer -->|"upsert / deactivate (Actief=false)"| Profiel
```

- Same semantics as Klant: last snapshot wins, idempotent upsert (duplicates and replays are
  harmless; at-least-once), role absent or empty set or tombstone: an existing profile gets
  `Actief = false`, never created or deleted from a snapshot without the role; unknown roles
  ignored; invalid snapshots are logged and skipped, no DLQ. Redis through `IUnitOfWork`; rebuild
  by replaying the topic with a fresh consumer group.

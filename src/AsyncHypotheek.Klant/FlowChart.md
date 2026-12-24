# Klant: HTTP endpoints and Kafka consumers

Routes and consumers registered by `Configuration/MiddlewareConfig.cs` and
`Features/Profielen/Feature.cs`. Kafka processing is asynchronous.

```mermaid
flowchart LR
    Client["HTTP client"]
    Rollen@{ shape: h-cyl, label: "user-rollen (compacted)" }
    Consumer["KlantProfielConsumer (role Klant only)"]
    Profiel[("KlantProfiel in Redis, keyed by KlantId = SubjectId")]
    UI["GET /klant and subpaths: embedded UI"]

    Client --> UI
    Rollen --> Consumer -->|"upsert / deactivate (Actief=false)"| Profiel
```

- `user-rollen` is produced by the Security service (key `SubjectId`, value `UserRollen`,
  full role set; a deactivated Gebruiker has an empty role set). See
  [ADR 0013](../../docs/architecture/decisions/0013-gebruikers-rollen-en-profielen.md).
- The consumer reads the raw message and never throws on bad input. Last snapshot wins and
  the upsert is idempotent, so duplicate delivery and replays are harmless (at-least-once; no
  exactly-once assumption). Role `Klant` present: create or reactivate (`Actief = true`);
  absent (including an empty set or a tombstone): an existing profile gets `Actief = false`,
  a profile is never created or deleted. Shared fields (`Email`, `Voornaam`, `Achternaam`)
  are overwritten from each accepted snapshot. Unknown roles are ignored.
- An invalid snapshot (key not a GUID or different from `UserId`, missing `Rollen`, `Email`
  or `Voornaam`, unreadable JSON) is logged (`SnapshotOvergeslagen`, no payload) and skipped;
  there is no DLQ. A new Gebruiker's profile appears once the snapshot is consumed
  (eventually consistent).
- Storage: Redis through `IUnitOfWork` (this service has no database). Rebuild the profiles
  by replaying `user-rollen` with a fresh consumer group.
- The stub `User` with `PasswordHash`, the `users` consumer and `/klant/api/users` are removed.
- Other HTTP handling: `/ready`, `/startup`, `/liveness` (any method),
  `/klant/antiforgery` token handling via `MapAntiForgery("/klant")`, and embedded UI static
  files with an index.html fallback under `/klant` via `MapUI("/klant")`. OpenAPI and Scalar
  (`/openapi`) are mapped only in development or testing.
- SSE channels buffer at most 100 messages per subscriber and drop the oldest
- `EventChannel<T>` broadcasts through Redis pub/sub (`ConnectionStrings:Redis`), so every service instance delivers every event to its SSE clients; delivery is at-most-once.
  messages when full; SSE is not a durable history.

## Not yet built

- Klant resolving "my" dossiers through `Hypotheekgever.KlantSubjectId` and a guard on the
  `Klant` `role` claim: the Klant service has no API or UI screens yet, so nothing is guarded.

# Adviseur: HTTP endpoints and Kafka consumers

Routes and consumers registered by `Configuration/MiddlewareConfig.cs`, `Features/Dossiers/Feature.cs`,
`Features/Auth/Feature.cs`, `Features/AntiForgery/Feature.cs` and `Features/Version/Feature.cs`. Kafka
processing is asynchronous.

```mermaid
flowchart LR
    Client["HTTP client"]
    Client --> Antiforgery["GET /antiforgery/token"] & Version["GET /version"]
    Client -->|"cookie ah_access"| Api["/api/* (policy Regiseur)"]
    Api --> Me["GET /api/me"]
    Api --> ListD["GET /api/dossiers?zoek&sorteer&status&pagina&grootte"] & GetD["GET /api/dossiers/{id}"]
    ListD & GetD -->|"RegiseurId = sub (IRegiseurContext)"| Pg[("Postgres adviseurdb: dossiers, medewerker_namen, hypotheekgever_namen")]
    Topics["Kafka state topics: dossiers, medewerkers, hypotheekgevers"] -->|"idempotent upsert by id"| Pg
    Api -.->|"JWT signature check"| Cache[("JWKS key cache")]
    Cache -.->|"timer / unknown kid, rate-limited"| Security["Security GET /.well-known/jwks.json"]
```

- Authentication: every `/api` route requires the `ah_access` cookie JWT, validated
  locally (RS256, issuer, audience, expiry) with Security's JWKS. This JWKS fetch is
  the single permitted service-to-service HTTP call (ADR 0001 amendment); the base
  address comes from `WithReference(security)` (`services:security:*`) or
  `Auth:SecurityBaseAddress`. Keys are cached, refetched every 10 min and on an
  unknown `kid` (at most once per 30 s), and kept when Security is down.
- Errors are 401 JSON `{code, message}` without redirect: `niet_ingelogd`,
  `token_verlopen`, `token_ongeldig`; a valid token of another domain gives 403
  `geen_toegang`. Session revocation is not checked locally (only Security's `/me`
  does), so a revoked session stays valid until the 15 min token expires.
- The Regiseur scope is `IRegiseurContext.MedewerkerId` (token `sub`); `DossierQueries`
  applies it as a mandatory `RegiseurId` predicate to every query. It is never a
  parameter. A foreign Dossier id returns 404 `dossier_niet_gevonden`, same as an unknown one.
- Dossier read model (Postgres `adviseurdb`, EF migration `InitialDossierReadModel`,
  migrated at startup): consumers on the state topics `dossiers`, `medewerkers` and
  `hypotheekgevers` (key = id, value = local copies of the producers' state, see
  `Features/Dossiers/StateContracts.cs`) upsert by id, last write wins, so duplicates and
  replays are safe. The row holds denormalised Hypotheekgever name, Regiseur name,
  number of Financieringen, `dossiernummer` (unique index), `aangemaakt_op` and the
  derived `status` (`Open`, or `OfferteAangevraagd` when `OfferteAangevraagdDoor` is set).
  Name topics update the name tables and all affected rows; a Dossier arriving first shows
  empty names until the names arrive. A `WijzigRegiseur` (new `RegiseurId` on `dossiers`)
  moves the row to the other Regiseur's list. Malformed states (no id/dossiernummer, a
  dossiernummer owned by another Dossier) are logged and skipped, not retried.
- `GET /api/dossiers`: `zoek` (case-insensitive contains on Hypotheekgever name or
  Dossiernummer), `sorteer` = `achternaam` (default) or `aangemaakt` (newest first), both
  with a Dossiernummer tiebreak, `status` = `Open` | `OfferteAangevraagd` (AND with `zoek`),
  `pagina` (>= 1) and `grootte` (default 25, 1..100). Invalid `status`, `sorteer` or paging
  gives 400 `ongeldige_status` / `ongeldige_sortering` / `ongeldige_paginering`.
- Known gap: the `hypotheekgevers` state currently only carries `Id`, so Hypotheekgever
  names stay empty (and `achternaam` ordering falls back to Dossiernummer) until the Dossier
  service publishes names; the local contract already reads optional `Voornaam`/`Achternaam`.
  The Dossier state's `HypotheekgeverId` is also never set by the Dossier projector today.
- The Redis read side and SSE are untouched; Adviseur has no SSE endpoint for Dossiers yet.

- The app-local `/api/users` routes (producer on `user-events`, `users` consumer and
  channel) were removed: users are provisioned by Security from `medewerkers`
  and log in through Security.
- Known gap: `Domain/User` and its Redis repository registration are left in place
  but no longer fed.
- Other HTTP handling: `GET /antiforgery/token`, `GET /version`, and health
  checks at `/ready`, `/startup`, and `/liveness` (any method), and embedded UI
  static files with an index.html fallback via `MapUI()` (ADR 0008). OpenAPI and
  Scalar (`/openapi`) are mapped only in development or testing.
- No consumer is registered for `user-errors`.
- SSE channels buffer at most 100 messages per subscriber and drop the oldest
- `EventChannel<T>` broadcasts through Redis pub/sub (`ConnectionStrings:Redis`), so every service instance delivers every event to its SSE clients; delivery is at-most-once.
  messages when full; SSE is not a durable history.

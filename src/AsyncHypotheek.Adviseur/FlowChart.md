# Adviseur: HTTP endpoints and Kafka consumers

Routes and consumers registered by `Configuration/MiddlewareConfig.cs`,
`Features/Auth/Feature.cs`, `Features/AntiForgery/Feature.cs` and `Features/Version/Feature.cs`. Kafka
processing is asynchronous.

```mermaid
flowchart LR
    Client["HTTP client"]
    Client --> Antiforgery["GET /antiforgery/token"] & Version["GET /version"]
    Client -->|"cookie ah_access"| Api["/api/* (policy Regiseur)"]
    Api --> Me["GET /api/me"]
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
- The Regiseur scope is `IRegiseurContext.MedewerkerId` (token `sub`) for repository
  predicates; no repository uses it yet.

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

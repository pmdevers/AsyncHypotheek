# Security: HTTP endpoints and Kafka consumers

Security is the identity provider. Routes, consumers and projectors registered by
`Configuration/MiddlewareConfig.cs`, `Features/Auth/Feature.cs` and
`Features/Users/Feature.cs`. Kafka processing is asynchronous. The browser reaches
the `/auth/*` routes through the gateway on the single origin (the gateway itself is
a separate ticket); `/.well-known/jwks.json` is read by Adviseur for key discovery
(documented exception to ADR 0001, not yet implemented on the Adviseur side).

```mermaid
flowchart LR
    Browser["Browser (via gateway)"]
    Verifier["Adviseur (JWT validation)"]

    subgraph Auth["Auth (/auth, state-changing routes require X-XSRF-TOKEN)"]
        AToken["GET /auth/antiforgery/token"]
        ALogin["POST /auth/login (rate limit 5/min per IP and email)"]
        ARefresh["POST /auth/refresh"]
        ALogout["POST /auth/logout"]
        AMe["GET /auth/me"]
        AJwks["GET /.well-known/jwks.json"]
        ASessions["SessionService + SigningKeyRing"]
    end

    subgraph Users["Users (per domain Adviseur / Klant)"]
        UEvents@{ shape: h-cyl, label: "user-events" }
        UProjector["UserProjector (consumer)"]
        UState@{ shape: h-cyl, label: "users" }
        UErrors@{ shape: h-cyl, label: "user-errors" }
        UStore["User aggregate store"]
    end

    SecurityDB[("PostgreSQL / AsyncHypotheekSecurity")]

    Browser --> AToken
    Browser --> ALogin --> ASessions
    Browser --> ARefresh --> ASessions
    Browser --> ALogout --> ASessions
    Browser --> AMe --> ASessions
    Verifier --> AJwks --> ASessions
    ASessions <--> SecurityDB

    UProjector --> UEvents
    UProjector -->|"state"| UState
    UProjector -->|"error"| UErrors
    UProjector <--> UStore <--> SecurityDB
```

## Session model

- `POST /auth/login` (`{ domain, email, password }`) checks the credentials against
  the user of that domain and sets two `HttpOnly`, `Secure`, `SameSite=Lax` cookies:
  the signed RS256 JWT `ah_access` (path `/`, 15 min; `sub` is the user's
  `SubjectId`, the MedewerkerId for Adviseur) and the opaque `ah_refresh` (path
  `/auth`, 12 h absolute). The response and `GET /auth/me` return
  `{ subjectId, domain, email, name, expiresAt }`.
- `POST /auth/refresh` rotates the refresh token (only its SHA-256 hash is stored in
  `RefreshTokens`) and issues a new pair. Presenting an already used or revoked
  token revokes the whole session. `POST /auth/logout` revokes the session and
  clears both cookies.
- Errors are JSON `{ code, message }`: `onjuiste_gegevens`, `niet_ingelogd`,
  `token_verlopen`, `token_ongeldig`, `sessie_ongeldig`, `sessie_verlopen` (all 401),
  `te_veel_pogingen` (429, with `Retry-After`) and `antiforgery_ongeldig` (400).
- `GET /.well-known/jwks.json` publishes the public keys of `SigningKeys`. A new key
  is published at once but signs only after one token lifetime plus a margin; the
  key it replaces stays published for one more lifetime plus margin
  (`Infrastructure/Tokens/SigningKeyPolicy.cs`). Keys rotate every 30 days.

## Notes

- `user-events` has to be produced by the Dossier service when a Medewerker is
  created (`UserCreated(SubjectId, Name, PasswordHash)`, key `adviseur:<email>`).
  That producer and the Klant-side one are separate tickets and do not exist yet;
  the existing Adviseur `/api/users` producer still emits the old event shape and
  key. `users` is consumed by the Adviseur and Klant services (see their
  `FlowChart.md`), which still expect the old key.
- Other HTTP handling: `/ready`, `/startup`, `/liveness` (any method) and the
  antiforgery middleware. OpenAPI and Scalar (`/openapi`) are mapped only in
  development or testing.
- No consumer is registered for `user-errors`.
- Users, refresh tokens and signing keys live in the service's own
  `AsyncHypotheekSecurity` database.
- Not in this slice: account lockout, cleanup of expired refresh tokens, and
  forwarded-header handling for the client IP behind the gateway.

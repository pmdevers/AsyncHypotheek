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
        APassword["POST /auth/password (invite token + new password)"]
        ADevCreate["POST /development/adviseurs (Development only)"]
        AMe["GET /auth/me"]
        AJwks["GET /.well-known/jwks.json"]
        ASessions["SessionService + SigningKeyRing"]
    end

    subgraph Users["Users (per domain Adviseur / Klant)"]
        UEvents@{ shape: h-cyl, label: "user-events" }
        UProjector["UserProjector (consumer)"]
        MState@{ shape: h-cyl, label: "medewerkers (Dossier service)" }
        UProvision["ProvisionAdviseur (consumer)"]
        USync["DevelopmentAdviseurPasswordSynchronizer"]
        UTokens[("PasswordTokens (hashed)")]
        UState@{ shape: h-cyl, label: "users" }
        UErrors@{ shape: h-cyl, label: "user-errors" }
        UStore["User aggregate store"]
    end

    SecurityDB[("PostgreSQL / AsyncHypotheekSecurity")]

    Browser --> AToken
    Browser --> ALogin --> ASessions
    Browser --> ARefresh --> ASessions
    Browser --> ALogout --> ASessions
    Browser --> APassword -->|"UserPasswordChanged"| UEvents
    Browser --> ADevCreate -->|"UserCreated with development password hash"| UEvents
    APassword <--> UTokens
    MState --> UProvision
    UProvision -->|"UserCreated, UserInvited"| UEvents
    UProvision <--> UTokens
    USync -->|"UserPasswordChanged (Development only)"| UEvents
    Browser --> AMe --> ASessions
    Verifier --> AJwks --> ASessions
    ASessions <--> SecurityDB

    UProjector --> UEvents
    UProjector -->|"state"| UState
    UProjector -->|"error"| UErrors
    UProjector <--> UStore <--> SecurityDB
    UTokens <--> SecurityDB
```

## Provisioning Adviseur users

- `POST /development/adviseurs` is mapped only in the `Development` environment
  and requires the antiforgery header. It accepts an email, password and optional
  display name, hashes the password in Security, and produces `UserCreated` for
  a new Adviseur identity. It answers `202`; the user can log in after the
  projector applies the event. This endpoint creates an identity only; normal
  Medewerker provisioning remains the production-compatible path.

- Security consumes the `medewerkers` state topic (key `MedewerkerId`; only `Id`,
  `Voornaam`, `Achternaam`, `Email` are read). For each Medewerker without a user it
  produces `UserCreated(SubjectId = MedewerkerId, Name, PasswordHash = null)` and
  `UserInvited(Token, ExpiresAt)` on `user-events` (key `adviseur:<email>`, so both
  keep their order). The projector remains the only writer of `users`; a user
  without password has status `Uitgenodigd` and cannot log in.
- The invite token (32 random bytes, base64url) is valid 48 h and single use. Only
  its SHA-256 hash is stored in `PasswordTokens`. The token itself travels in the
  `UserInvited` event; in Development it is also logged (never in other
  environments). Sending the invite by email is not built.
- `POST /auth/password` (`{ token, password }`, antiforgery required) checks the
  token, requires at least 12 characters, produces `UserPasswordChanged` and
  consumes the token; it answers 202. Errors (400): `uitnodiging_ongeldig`,
  `wachtwoord_ongeldig`. The user becomes `Actief` once the projector applies the
  event.
- Duplicates and replays are harmless: a Medewerker whose user exists, or who has
  an unexpired unused token, is skipped; a duplicate `UserCreated` is rejected by
  the projector. Medewerkers without a valid email are skipped with a warning.
- Development seed: the Dossier service (`src/AsyncHypotheek`, Development only,
  `Seed:Medewerker` in `appsettings.Development.json`) produces `MedewerkerCreated`
  with a fixed id for the first Medewerker.
- Gaps: an expired, unused invite is not re-issued (needs the password-reset
  flow); Klant provisioning (`hypotheekgevers`, domain `Klant`) is not built.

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

- `user-events` is produced by Security itself (`ProvisionAdviseur`, `POST /auth/password`);
  the old Adviseur `/api/users` producer is removed. The Klant-side producer does not
  exist yet. `users` is still consumed by the Klant service (see its `FlowChart.md`),
  which expects the old key and shape.
- Other HTTP handling: `/ready`, `/startup`, `/liveness` (any method) and the
  antiforgery middleware. OpenAPI and Scalar (`/openapi`) are mapped only in
  development or testing.
- No consumer is registered for `user-errors`.
- Users, refresh tokens and signing keys live in the service's own
  `AsyncHypotheekSecurity` database.
- Not in this slice: account lockout, cleanup of expired refresh tokens, and
  forwarded-header handling for the client IP behind the gateway.

## Planned: rollen and admin portal (not implemented)

Decided in [ADR 0013](../../docs/architecture/decisions/0013-gebruikers-rollen-en-profielen.md)
and [ADR 0014](../../docs/architecture/decisions/0014-admin-portal-in-security.md).
Nothing below is registered yet; the diagram above stays the active behavior until
the cutover. Remove this section and update the diagram when implemented.

```mermaid
flowchart LR
    Beheer["Beheerder (admin portal /beheer)"]
    Adviseur["Adviseur portal"]
    Config["Hoofdbeheerder configuration"]

    Cmd["Create and invite / role API (Beheerder-only)"]
    Sync["HoofdbeheerderSynchronizer (startup)"]
    Invite["hypotheekgever-uitnodigingen consumer"]
    UEvents@{ shape: h-cyl, label: "user-events" }
    Req@{ shape: h-cyl, label: "hypotheekgever-uitnodigingen" }
    Rollen@{ shape: h-cyl, label: "user-rollen (compacted, key SubjectId)" }
    Link@{ shape: h-cyl, label: "hypotheekgever-koppelingen" }
    Proj["UserProjector"]

    Beheer --> Cmd -->|"UserCreated, UserInvited, RolesChanged"| UEvents
    Config --> Sync -->|"upsert Hoofdbeheerder"| UEvents
    Adviseur --> Req --> Invite -->|"UserCreated/UserInvited, UserRolToegewezen (Klant)"| UEvents
    Invite -->|"link event"| Link
    UEvents --> Proj -->|"snapshot"| Rollen
```

- Login takes `{ email, password, portal }`; the token carries repeated `role`
  claims instead of `domain`; `SessionResponse` returns `roles`.
- `medewerkers`, `ProvisionAdviseur`, `POST /development/adviseurs` provisioning
  by domain and the `domain:email` key are removed; the event key becomes the
  normalized email. `users` is no longer consumed by any portal.
- The link-event topic name `hypotheekgever-koppelingen` is a proposal; fix it
  during implementation.

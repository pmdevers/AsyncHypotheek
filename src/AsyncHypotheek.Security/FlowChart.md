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

    subgraph Users["Users (Gebruiker per email + Rollen)"]
        UEvents@{ shape: h-cyl, label: "user-events" }
        UProjector["UserProjector (consumer)"]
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
    USync -->|"UserCreated (if missing) and UserPasswordChanged (Development only)"| UEvents
    Browser --> AMe --> ASessions
    Verifier --> AJwks --> ASessions
    ASessions <--> SecurityDB

    UProjector --> UEvents
    UProjector -->|"state"| UState
    UProjector -->|"error"| UErrors
    UProjector <--> UStore <--> SecurityDB
    UTokens <--> SecurityDB
```

## Development seed and invite tokens

- `POST /development/adviseurs` is mapped only in the `Development` environment
  and requires the antiforgery header. It accepts an email, password and optional
  display name, hashes the password in Security, and produces `UserCreated` for
  a new Adviseur identity. It answers `202`; the user can log in after the
  projector applies the event.
- Development seed (`Seed:Adviseur`, `AdviseurSeedOptions`): `DevelopmentAdviseurPasswordSynchronizer`
  produces `UserCreated` for the configured Adviseur when no such user exists and keeps its
  password in sync with `UserPasswordChanged`. Event production is at-least-once; the projector
  rejects a repeated `UserCreated`. Adviseurs are no longer provisioned from another service.
- A user without password has status `Uitgenodigd` and cannot log in. The invite token (32 random bytes,
  base64url) is valid 48 h and single use. Only its SHA-256 hash is stored in `PasswordTokens`. The token
  itself travels in the `UserInvited` event; in Development it is also logged (never in other
  environments). The invite link is relative, `/adviseur/wachtwoord?token=…`, and is served by the Adviseur UI through
  the gateway. Sending the invite by email is not built.
- `POST /auth/password` (`{ token, password }`, antiforgery required) checks the
  token, requires at least 12 characters, produces `UserPasswordChanged` and
  consumes the token; it answers 202. Errors (400): `uitnodiging_ongeldig`,
  `wachtwoord_ongeldig`. The user becomes `Actief` once the projector applies the
  event.
- Gaps: Klant and Acceptant have no API or UI screens yet.

## Session model

- `POST /auth/login` (`{ email, password, portal }`) checks the credentials and the
  portal's role and sets two `HttpOnly`, `Secure`, `SameSite=Lax` cookies:
  the signed RS256 JWT `ah_access` (path `/`, 15 min; `sub` is the user's
  `SubjectId`, the RegiseurId for an Adviseur) and the opaque `ah_refresh` (path
  `/auth`, 12 h absolute). The response and `GET /auth/me` return
  `{ subjectId, roles, email, name, expiresAt }`.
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

- `user-events` is produced by Security itself (the seed synchronizer, `POST /auth/password`, the
  `/auth/gebruikers` API and `InviteHypotheekgever`); the old Adviseur `/api/users` producer is removed. The Klant-side
  producer does not exist yet. The Klant and Acceptant services no longer have a user feature.
- Other HTTP handling: `/ready`, `/startup`, `/liveness` (any method) and the
  antiforgery middleware. OpenAPI and Scalar (`/openapi`) are mapped only in
  development or testing.
- No consumer is registered for `user-errors`.
- Users, refresh tokens and signing keys live in the service's own
  `AsyncHypotheekSecurity` database.
- Not in this slice: account lockout, cleanup of expired refresh tokens, and
  forwarded-header handling for the client IP behind the gateway.

## Rollen and Beheerder API (steps 1–3, active)

Decided in [ADR 0013](../../docs/architecture/decisions/0013-gebruikers-rollen-en-profielen.md)
and [ADR 0014](../../docs/architecture/decisions/0014-admin-portal-in-security.md).

```mermaid
flowchart LR
    Beheer["Beheerder (cookie)"]
    UI["GET /beheer and subpaths: embedded UI (login, geen-toegang, gebruikers)"]
    Config["Hoofdbeheerder configuration (AppHost parameters)"]
    Api["/auth/gebruikers (RequireBeheerder filter)"]
    Sync["HoofdbeheerderSynchronizer (startup)"]
    UEvents@{ shape: h-cyl, label: "user-events" }
    Proj["UserProjector"]

    Beheer --> UI -->|"list/search, assign/remove roles, deactivate/reactivate, create-and-invite, reissue invite"| Api
    Api -->|"UserCreated, UserInvited, UserRolToegewezen, UserRolVerwijderd, UserDeactivated, UserReactivated, RolesChanged"| UEvents
    Config --> Sync -->|"UserCreated (IsSystem)"| UEvents
    UEvents --> Proj
```

- Admin portal: the Vue UI in `Features/UI` (ADR 0008 stack, embedded `dist`) is mapped at `/beheer`
  (`app.MapUI("/beheer")`) and reached through the gateway route `/beheer/{**catch-all}`. It logs in with portal
  `beheer`, is Beheerder-gated, and uses only `/auth/gebruikers`: list/search, assign and remove roles, deactivate and
  reactivate, create-and-invite (the one-time invite link is shown once), and reissue an invite.
- The Hoofdbeheerder is configured through the AppHost parameters `hoofdbeheerder-email` and
  `hoofdbeheerder-password` (secret), passed as `Hoofdbeheerder__Email` and `Hoofdbeheerder__Password`; in production
  through the ExternalSecret `asynchypotheek-hoofdbeheerder`.
- One user per normalized email (`UserKey` = email) with a set of `Rollen`
  (Klant, Adviseur, Acceptant, Beheerder; at least one). The token carries repeated
  `role` claims; there is no `domain` claim. `POST /auth/login` takes
  `{ email, password, portal }` and requires the portal's role (`beheer` needs
  Beheerder): 401 for wrong credentials or a deactivated user, 403 `geen_toegang`
  for a missing role. `SessionResponse` returns `roles`.
- `/auth/gebruikers` (Beheerder only, antiforgery on writes): `GET` list/search/page,
  `POST` create-and-invite (201 with invite link, 409 `gebruiker_bestaat`),
  `POST /{id}/uitnodiging`, `PUT|DELETE /{id}/rollen/{rol}`,
  `POST /{id}/deactiveren|activeren`. Own roles and the system user cannot be changed;
  the last role cannot be removed. Role removal and deactivation revoke sessions.
- Hoofdbeheerder: `Hoofdbeheerder` config section (Email, Name, Password, SubjectId);
  created/re-synced at startup, fails fast outside Development without config.
  Its email cannot be changed (it is the aggregate key).

## `user-rollen` and the Hypotheekgever invite (active, ADR 0013 step 2)

- `PublishUserRollen` consumes `users` and produces `UserRollen {UserId, Rollen[], Email, Voornaam, Achternaam}` to the
  compacted topic `user-rollen`, key `SubjectId`, after every user event (create, role change, deactivation, and so on).
  The value is a full snapshot with no credentials. A deactivated user gets an empty `Rollen` array. It is at-least-once
  and idempotent: the same state produces the same snapshot, and consumers apply the last one. `Voornaam` is the first
  word of the single `Name`, `Achternaam` the rest (may be empty). The Hoofdbeheerder is upserted directly into the
  database, not via events, and has no snapshot (Beheerder only, no portal profile).
- `InviteHypotheekgever` consumes `hypotheekgever-uitnodigingen` (`HypotheekgeverUitnodiging`: HypotheekgeverId, Email,
  Voornaam, Achternaam, AdviseurId; key HypotheekgeverId). It validates the request (valid email, names, requester is an
  active Adviseur) and skips and logs invalid ones (no DLQ). An existing Gebruiker gets the `Klant` role added if
  missing (system users and deactivated users are skipped); a new one is created with a SubjectId derived from the email
  (`UserCreated` with `Klant` plus `UserInvited`). An invite token is issued only when the user has no password and no
  outstanding token, so redelivery does not issue more tokens. The result is published as `user-rollen` and as
  `HypotheekgeverKlantGekoppeld` on `hypotheekgever-koppelingen` (key HypotheekgeverId; the topic name is a proposal),
  which the main service relays as `KlantGekoppeld`. No exactly-once is assumed: every step is idempotent.
- `user-rollen`, `hypotheekgever-uitnodigingen` and `hypotheekgever-koppelingen` are created by the AppHost and
  `tools/create-topics.sh`; `user-rollen` with `cleanup.policy=compact`.

## Open gaps

- Showing the invite link to the inviting Adviseur (`UserInvited` back to the Adviseur portal) is not built.
- Klant and Acceptant have no API or UI screens yet, and the main service endpoints are legacy anonymous routes
  behind the gateway; they are not yet guarded by roles.

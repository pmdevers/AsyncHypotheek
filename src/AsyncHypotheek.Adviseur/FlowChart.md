# Adviseur: HTTP endpoints and Kafka consumers

Routes and consumers registered by `Configuration/MiddlewareConfig.cs`, `Features/Dossiers/Feature.cs`, `Features/Hypotheekgevers/Feature.cs`, `Features/Medewerkers/Feature.cs`,
`Features/Auth/Feature.cs`, `Features/AntiForgery/Feature.cs` and `Features/Version/Feature.cs`. Kafka
processing is asynchronous.

```mermaid
flowchart LR
    Client["HTTP client"]
    Client --> UI["GET /adviseur and subpaths: embedded UI"]
    Client --> Antiforgery["GET /antiforgery/token"] & Version["GET /version"]
    Client -->|"cookie ah_access"| Api["/api/* (policy Regiseur)"]
    Api --> Me["GET /api/me"]
    Api --> ListD["GET /api/dossiers?zoek&sorteer&status&pagina&grootte"] & GetD["GET /api/dossiers/{id}"] & Stream["GET /api/dossiers/stream (SSE)"]
    Api --> PostD["POST /api/dossiers"] & PostR["POST /api/dossiers/{id}/regiseur"] & PostH["POST /api/hypotheekgevers"] & ListH["GET /api/hypotheekgevers?zoek"] & ListM["GET /api/medewerkers?zoek"]
    DEv@{ shape: h-cyl, label: "dossier-events" }
    HEv@{ shape: h-cyl, label: "hypotheekgever-events" }
    PostD -->|"legacy only: DossierCreated, key DossierId"| DEv
    PostR -->|"legacy only: WijzigRegiseur, key DossierId"| DEv
    PostR -.->|"legacy only: own Dossier (RegiseurId = sub) and target exists"| Pg
    PostH -->|"HypotheekgeverCreated, key HypotheekgeverId"| HEv
    PostD -.->|"legacy only: Regiseur and Hypotheekgever exist"| Pg
    subgraph Aanvragen["Greenfield only: Aanvragen:Enabled"]
        Koppel["POST /api/dossiers/{id}/financieringen"]
        Offerte["POST /api/dossiers/{id}/offerte-aanvragen"]
        Voorbereid["POST /api/dossiers/{id}/financieringen/voorbereiden"]
        Beschikbaar["GET /api/dossiers/aanvragen"]
        Resultaat["GET /api/dossiers/verzoeken/{verzoekId}"]
        Verstuur["DossierVerzoeken: ActorId from verified sub"]
        Verzoeken@{ shape: h-cyl, label: "dossier-verzoeken" }
        Uitkomsten@{ shape: h-cyl, label: "dossier-uitkomsten" }
        Projectie["DossierUitkomsten consumer"]
        UitkomstStore[("Redis outcome projection")]
        Koppel & Offerte & Voorbereid --> Verstuur
        Verstuur -->|"with Idempotency-Key: lookup by requester and derived VerzoekId"| UitkomstStore
        Verstuur -->|"DossierVerzoek, key DossierId; ack before 202"| Verzoeken
        Uitkomsten -->|"DossierUitkomst, key VerzoekId"| Projectie --> UitkomstStore
        Resultaat -->|"lookup by verified requester (sub) and VerzoekId"| UitkomstStore
        UitkomstStore -->|"outcome or cache miss"| Resultaat
        Gekoppeld[("Redis linked financing IDs")]
    end
    PostD & PostR -->|"greenfield"| Verstuur
    Api --> Beschikbaar & Koppel & Offerte & Voorbereid & Resultaat
    ListH & ListM --> Pg
    ListD & GetD -->|"RegiseurId = sub (IRegiseurContext)"| Pg[("Postgres adviseurdb: dossiers, medewerker_namen, hypotheekgever_namen")]
    Dossiers@{ shape: h-cyl, label: "dossiers" }
    Medewerkers@{ shape: h-cyl, label: "medewerkers" }
    Hypotheekgevers@{ shape: h-cyl, label: "hypotheekgevers" }
    Dossiers & Medewerkers & Hypotheekgevers --> Topics["Dossier read-model consumers"]
    Topics -->|"greenfield dossier state only: replace linked IDs before SQL write"| Gekoppeld
    GetD -->|"greenfield only, after scoped SQL lookup: read by DossierId"| Gekoppeld
    Topics -->|"after commit: publish (new Regiseur; old Regiseur too on handover)"| Redis["Redis pub/sub EventChannel&lt;DossierWijziging&gt;"]
    Redis -->|"filter RegiseurId = sub; heartbeat 20 s; end at JWT exp"| Stream
    Topics -->|"upsert by id"| Pg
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
- Hypotheekgever names (`Voornaam`/`Achternaam`) and `HypotheekgeverId` on the Dossier state are now produced by the
  main API (#31) and read by the local state contracts.
- Greenfield mode (`Aanvragen:Enabled=true` at startup) replaces the two legacy dossier POST handlers
  and adds the financing and offer POSTs shown above. Only the authorized detail GET adds
  `financieringIds`; list items, SSE and the `dossiers` state wire shape are unchanged.
  - Detail first checks dossier ownership in Postgres, then reads the linked IDs from Redis.
    A missing snapshot, mismatched Regiseur or mismatched count does not supply any IDs. The drawer
    reloads the detail on dossier SSE updates and submits an offer with a selected linked ID.
    The snapshot is rebuildable: after Redis loss, stop Adviseur replicas and replay the retained
    `dossiers` snapshots for the Adviseur consumer group before relying on the list again.
    No schema change or historical migration is needed.
  - Create still takes `{regiseurId, hypotheekgeverId}`; handover takes `{regiseurId}`. Linking and requesting
    an offer both take `{financieringId}`. The technical preparation POST takes
    `{opzet: {totaalTeFinancieren, leningdelen}}`; the financing ID is derived from the server-namespaced
    request ID and returned in the successful outcome. The drawer can submit multiple Leningdelen
    using this route and opens the existing outcome view. Preparation queues a request for confirmation;
    it does not confirm or link the financing itself.
  - The portal validates input shape only. Aanvragen owns dossier access, source availability and the business
    decision. A broker-confirmed 202 (producer `acks=all`, idempotence enabled) is **not** business success.
    `Location` remains `/api/dossiers/{id}`; the response carries `{dossierId, verzoekId}` plus `regiseurId`
    for handover. On unconfirmed delivery, clients receive `503` and should retry with the same `Idempotency-Key`.
    Use a fresh UUID key per logical action and reuse it only for identical input. Without a key, a retry is a new
    request. Adviseur derives actor-scoped request IDs; the Aanvragen writer deduplicates by that ID, including
    when retries arrive before the first outcome. This is not exactly-once Kafka delivery.
  - `GET /api/dossiers/verzoeken/{verzoekId}` returns only the outcome fields (no actor or dossier snapshot),
    with `Cache-Control: no-store`; absent or foreign results both return `404`. The owner is the verified
    original requester, even if the dossier was handed over. The UI polls this endpoint on
    `/adviseur/verzoeken/{verzoekId}`, independently of GET/SSE dossier visibility.
  - Outcomes are projected to shared Redis without a TTL. Use a dedicated persistent greenfield Redis data
    volume (Aspire: `redis.WithDataVolume("asynchypotheek-aanvragen-greenfield-redis")`, with a short snapshot
    interval or AOF if required). After Redis loss or rollback, stop Adviseur replicas, reset **only**
    `dossier-uitkomsten` offsets for the Adviseur consumer group (default `asynchypotheek-adviseur-aanvragen`)
    to the earliest retained offsets, and restart them. Redelivery rewrites the same outcome. For complete
    recovery keep the full outcome history in Kafka, e.g. a compact-only topic keyed by `VerzoekId`.
    No new Adviseur migration is needed. The topics and downstream writers must be provisioned separately.
- Legacy dossier writes (`Aanvragen:Enabled=false`, the default; the main API is not called, ADR 0001):
  - Legacy `POST /api/dossiers` body `{regiseurId, hypotheekgeverId}` produces `DossierCreated(RegiseurId, AangemaaktOp, HypotheekgeverId)`
    (locally redeclared, PascalCase JSON, ids as GUID strings) to `dossier-events`, key = new `DossierId`, and answers
    202 `{dossierId}` with `Location /api/dossiers/{id}`. `AangemaaktOp` is `TimeProvider.GetUtcNow()`.
    No Dossiernummer: the main API projector assigns it. The Regiseur may be any Medewerker present in
    `medewerker_namen`, the Hypotheekgever must be in `hypotheekgever_namen`; otherwise 400 `regiseur_onbekend` /
    `hypotheekgever_onbekend`, missing/empty ids 400 `ongeldige_invoer`. Produce is at-least-once; there is no idempotency key
    (a client retry creates a second Dossier). The row appears in the read model asynchronously (UI polls `GET /api/dossiers/{id}`).
  - `POST /api/dossiers/{id}/regiseur` (reassign, decision #29, build #30; implemented here, not in the main API, because the
    gateway routes `/api/dossiers` to Adviseur and Adviseur owns the write endpoints, ADR 0001): body `{regiseurId}`.
    404 `dossier_niet_gevonden` if the Dossier is not the caller's (mandatory `RegiseurId` predicate; foreign == unknown),
    400 `ongeldige_invoer` for a missing/empty id, 400 `regiseur_onbekend` if the target is not in `medewerker_namen`; else produces
    `WijzigRegiseur` (wire property `MedewerkerId`, as in the main API) to `dossier-events`, key = `DossierId`, and answers 202
    `{dossierId, regiseurId}`. At-least-once, idempotent (last write wins). The old Regiseur gets `verwijderd` on the stream once
    the new state arrives. The unauthenticated main API route `.../wijzig-regiseur` was removed (nothing else used it).
  - `POST /api/hypotheekgevers` body `{voornaam, achternaam}` (trimmed, non-empty, max 100; else 400 `ongeldige_invoer`) produces
    `HypotheekgeverCreated(Id, Voornaam, Achternaam)` to `hypotheekgever-events`, key = new `HypotheekgeverId`, answers 202
    `{hypotheekgeverId}`. It reaches `hypotheekgever_namen` only after the main API projected it and the `hypotheekgevers`
    consumer ran. No duplicate detection.
  - `GET /api/hypotheekgevers?zoek=` and `GET /api/medewerkers?zoek=` return `[{id, naam}]` (case-insensitive contains on name,
    max 20, ordered by name) from `hypotheekgever_namen` / `medewerker_namen`. Not scoped to the Regiseur (shared lists).
- `GET /api/dossiers/stream` (SSE, decision ticket #9): one stream per tab, filtered server-side to
  `IRegiseurContext.MedewerkerId` (never a parameter). Wire format: `id: <guid>`, `event: dossier`,
  `data: {"type":"bijgewerkt"|"verwijderd","dossierId","versie","dossier":{...}|null}`. `dossier` is the
  `GET /api/dossiers/{id}` DTO (incl. `versie`) for `bijgewerkt` and `null` for `verwijderd`. Clients
  ignore events whose `versie` is lower than what they hold. `: heartbeat` comment every 20 s; the
  stream ends cleanly at the access-token `exp` (claim `exp`, copied by the auth handler) and the client
  reconnects after a refresh and refetches (SSE has no history, ADR 0009). The first frame is a
  `: connected` comment; the Redis subscription is made lazily right after it, so an event in that
  instant can be missed (refetch-on-open covers it).
- Realtime publishing: `DossierReadModel` bumps `dossiers.versie` (EF migration `AddDossierVersie`)
  on every committed write (Dossier upsert, and Regiseur/Hypotheekgever name refresh of affected rows)
  and then publishes a `DossierWijziging` through `DossierPublisher` onto the Adviseur-local
  `EventChannel<DossierWijziging>` (Redis pub/sub, at-most-once). A `RegiseurId` change publishes
  `verwijderd` to the old Regiseur (same `versie` as the new row) and `bijgewerkt` to the new one.
  A failed publish is logged and does not fail the Kafka consumer (the row is already committed;
  retrying would only re-bump `versie`).

- The app-local `/api/users` routes (producer on `user-events`, `users` consumer and
  channel) were removed: users are provisioned by Security from `medewerkers`
  and log in through Security.
- Known gap: `Domain/User` and its Redis repository registration are left in place
  but no longer fed.
- Other HTTP handling: `GET /antiforgery/token`, `GET /version`, and health
  checks at `/ready`, `/startup`, and `/liveness` (any method), and embedded UI
  static files with an index.html fallback under `/adviseur` via `MapUI("/adviseur")` (ADR 0008). OpenAPI and
  Scalar (`/openapi`) are mapped only in development or testing.
- No consumer is registered for `user-errors`.
- SSE channels buffer at most 100 messages per subscriber and drop the oldest
- `EventChannel<T>` broadcasts through Redis pub/sub (`ConnectionStrings:Redis`), so every service instance delivers every event to its SSE clients; delivery is at-most-once.
  messages when full; SSE is not a durable history.

## Planned: AdviseurProfiel and Regiseur (not implemented)

Per [ADR 0013](../../docs/architecture/decisions/0013-gebruikers-rollen-en-profielen.md).
The diagram above stays the active behavior until the cutover.

```mermaid
flowchart LR
    Rollen@{ shape: h-cyl, label: "user-rollen" }
    Consumer["user-rollen consumer (role Adviseur only)"]
    Profiel[("adviseur_profielen keyed by AdviseurId = SubjectId")]
    Reassign["POST /api/dossiers/{id}/regiseur (ReassignDossier)"]
    Invite["POST /api/hypotheekgevers/{id}/uitnodigen"]
    Req@{ shape: h-cyl, label: "hypotheekgever-uitnodigingen" }
    Rollen --> Consumer --> Profiel
    Reassign -->|"validate active profile, else 422"| Profiel
    Invite --> Req
```

- `medewerkers` consumer and `medewerker_namen` are replaced by `adviseur_profielen`;
  `GET /api/medewerkers?zoek` becomes an Adviseur search over active profiles.
- Regiseur scope is `IRegiseurContext.RegiseurId` (token `sub`). `WijzigRegiseur`
  carries `RegiseurId`. Validation is write-time only; dossiers of a deactivated
  Adviseur stay and are flagged "Regiseur inactief". The current Regiseur, or any
  active Adviseur for an inactive Regiseur's dossiers, may reassign.
- The invite route name is a proposal; the request topic `hypotheekgever-uitnodigingen`
  is decided. The invite link returns through `UserInvited`.

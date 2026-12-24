# Hand-off spec: Gebruikers met Rollen en profielen

Source of truth: [ADR 0013](decisions/0013-gebruikers-rollen-en-profielen.md) and
[ADR 0014](decisions/0014-admin-portal-in-security.md). Terms: `GLOSSARY.md`.
Wayfinder map: https://github.com/pmdevers/AsyncHypotheek/issues/68.
Status: implemented, steps 1–3 (see the implementation notes in ADR 0013 and 0014;
remaining gaps: Klant/Acceptant/main guards not applicable yet, invite link back to the
inviter, obsolete Developer service). The text below is the original hand-off plan. The
"Planned" sections in each service's `FlowChart.md` have been removed.

## Cutover order (one coordinated cutover, fresh start)

Wipe Postgres, Redpanda and Redis; regenerate migrations; no data migration.

### 1. Security role model, token and login

- Replace `UserDomain` and the `Domain:Email` key with one `Gebruiker` per normalized email
  and a `Rollen` set (`Klant`, `Adviseur`, `Acceptant`, `Beheerder`); at least one role.
- Token: `sub`, `sid`, `email`, `name`, repeated `role`; drop `domain`. Claims-based
  policies on `role` in every portal.
- `POST /auth/login { email, password, portal }`: succeeds only when the user holds the
  portal's role (`beheer` requires Beheerder). `SessionResponse.roles` replaces `domain`.
- Beheerder-only role-management API: list/search, assign/remove roles (not own, not
  system user), deactivate/reactivate, create-and-invite, reissue invite. Events
  `UserRolToegewezen`, `UserRolVerwijderd`, `RolesChanged` (with acting `SubjectId`) on
  `user-events`.
- Create-and-invite reuses `UserCreated` + `UserInvited` (48 h single-use token, hashed,
  event key = normalized email); response returns the one-time link; `gebruiker_bestaat`
  for an existing email; reissue invalidates older tokens.
- Hoofdbeheerder: idempotent startup upsert from config (fixed `SubjectId`, email, name,
  password hash re-synced, refresh sessions revoked on change), read-only, fail fast outside
  Development when config is missing.
- Keep `POST /auth/password`; regenerate Security `InitialCreate`.

### 2. `user-rollen` and profiles

- Compacted topic `user-rollen`, key `SubjectId`, value `UserRollen { UserId, Rollen[],
  Email, Voornaam, Achternaam }`; published by the Security projector from `user-events`.
- Klant, Adviseur, Acceptant: consumer for own role; upsert on `UserId`, last snapshot
  wins; role absent => `Actief = false`; invalid snapshot logged and skipped; unknown role
  ignored; no DLQ. Profiles `KlantProfiel`/`AdviseurProfiel`/`AcceptantProfiel` keyed by
  typed `KlantId`/`AdviseurId`/`AcceptantId` (= `SubjectId`), fields: shared copies,
  `Actief`, timestamp.
- Hypotheekgever invite: Adviseur produces `hypotheekgever-uitnodigingen`; Security
  validates (requester is Adviseur, Klant role only), finds or creates the Gebruiker, adds
  Klant, creates token, publishes `user-rollen` and a link event; main service sets
  `Hypotheekgever.KlantSubjectId` from the link event only. Reject a different existing link.
- Dossier: `RegiseurId` = `SubjectId`; `WijzigRegiseur.RegiseurId`; write-time validation
  against active `AdviseurProfiel` (422); `ReassignDossier` by current Regiseur or any
  active Adviseur for an inactive Regiseur; overview flag "Regiseur inactief".
  Aanvragen `OfferteAanvragen` embeds a Regiseur snapshot, rejected if inactive.

### 3. Guards and removal

- Remove `medewerkers`, `medewerker-events`, `medewerker-errors`, `MedewerkerState`,
  `ProvisionAdviseur`, `POST /medewerkers` and the Medewerker entity/feature, the stub
  `User` classes with `PasswordHash`, the Klant `users` consumer and the Acceptant user
  endpoints. Update Developer observers.
- Portal guards on `role` claims. Admin portal (`/beheer`, Security `Features/UI`, ADR 0008
  stack) with Gebruikers screens, gated on Beheerder.
- The system counts as working only after all three steps.

## Acceptance

- Tests (TUnit, ADR 0006/0010) for: login per portal, role assign/remove and the at-least-one
  rule, snapshot consumers (activate, deactivate, reactivate, invalid/unknown), invite flow
  incl. existing-email and already-linked cases, Regiseur validation and reassignment rules,
  Hoofdbeheerder protections.
- Idempotency, duplicates, retries and poison messages are handled as in ADR 0013; never claim
  exactly-once.
- Update `GLOSSARY.md`, skills and docs that mention Medewerker or `domain`
  (e.g. `docs/development/adviseur-login.md`, `AppHost/README.md`, `Developer/README.md`).

## Out of scope

Email delivery, self-service forgot-password, AVG erasure, per-permission claims,
data migration.

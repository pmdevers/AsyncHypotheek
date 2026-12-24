# ADR 0013: Gebruikers, rollen en profielen

- Status: Accepted; implemented (steps 1–3)
- Date: 2026-12-24

### Implementatiestatus

Steps 1–3 are implemented: roles and the Beheerder API, `user-rollen` profiles and
the Hypotheekgever invite, and the cutover (the Medewerker concept, its topics and
`UserDomain` are removed; Aanvragen uses a signed Regiseur snapshot). Remaining gaps:
Klant and Acceptant have no API or UI screens and the main service endpoints are
still legacy anonymous routes, so role guards there are not applicable yet; the
invite link is not shown back to the inviting Adviseur; the Developer service is
obsolete and should be deleted later.

## Context

Security owns identity, but only a single fixed domain per user (`UserDomain`)
exists, Adviseurs are provisioned from the Dossier service's `medewerkers`
topic, and the Klant, Adviseur and Acceptant services each keep a stub `User`
with a `PasswordHash`. Decided in the wayfinder map
[Gebruikers met Rollen en rol-specifieke profielen](https://github.com/pmdevers/AsyncHypotheek/issues/68).
Conforms to ADR 0001 (Kafka only), 0002 and 0004.

## Decision

**Rollen.** Security has one `Gebruiker` per normalized email; the
`Domain:Email` key goes away. A Gebruiker holds a set of roles, a fixed enum:
`Klant`, `Adviseur`, `Acceptant`, `Beheerder`. A new role is a code change plus
an ADR. At least one role must remain; removing a role deactivates that
profile. Only a Beheerder assigns or removes roles (admin portal, ADR 0014),
except the Klant role, which Security assigns when an Adviseur invites a
Hypotheekgever (below). The Medewerker entity is removed.

**Token and login.** The access token carries `sub` (Security `SubjectId`),
`sid`, `email`, `name` and repeated `role` claims; the `domain` claim is
removed. Portals authorize with claims-based policies on `role`. `POST
/auth/login` takes `{ email, password, portal }` and succeeds only if the user
holds the role for `portal`; `SessionResponse` returns `roles` (array).

**Event contract `user-rollen`.** A new compacted topic, key = `SubjectId`
(Guid, equals token `sub`), value = snapshot `UserRollen { UserId, Rollen[],
Email, Voornaam, Achternaam }` with the full role set. The `users` state topic
contains `PasswordHash` and is never a public contract. `user-events` gains
`UserRolToegewezen` / `UserRolVerwijderd`; the Security projector publishes the
snapshot. Klant, Adviseur and Acceptant each consume it for their own role
only; Beheerder has no consumer and the Dossier service does not consume it.
Consumers upsert on `UserId`; the last snapshot wins (per-key ordering, no
version or event-id table). Invalid snapshots (empty role set, missing
name/email) are logged and skipped, unknown roles ignored, transient errors
retried, no dead-letter topic. The `medewerkers` topic, `MedewerkerState`,
`ProvisionAdviseur` and the Medewerker feature are removed.

**Profielen.** Each portal keeps a profile (`KlantProfiel`, `AdviseurProfiel`,
`AcceptantProfiel`) keyed by `SubjectId` as a strongly typed id (`KlantId`,
`AdviseurId`, `AcceptantId`). `Email`, `Voornaam`, `Achternaam` are read-only
copies overwritten by each snapshot. A profile starts minimal (shared fields,
`Actief`, timestamp); role-specific fields are added later and never overwritten
by a snapshot. Role removed or Gebruiker deactivated: `Actief = false`, never
deleted; re-activation reuses the row and id. The stub `User` classes,
`PasswordHash`, the Klant `users` consumer and the dormant Acceptant user
endpoints are removed; portals trust only the Security token.

**Regiseur.** `Dossier.RegiseurId`, `DossierCreated` and `WijzigRegiseur` carry
the Security `SubjectId` (`WijzigRegiseur.MedewerkerId` is renamed
`RegiseurId`). On create and reassign the owning service checks for an active
`AdviseurProfiel` (422 otherwise); this is write-time only. Deactivation never
moves dossiers; the overview flags "Regiseur inactief". The current Regiseur may
reassign to another active Adviseur; any active Adviseur may reassign a Dossier
whose Regiseur is inactive. `OfferteAanvragen` embeds a Regiseur snapshot
(`SubjectId`, name, email) from the local `AdviseurProfiel` and is rejected if
the Regiseur is inactive.

**Creating and inviting.** One Beheerder-only "create and invite Gebruiker"
command in Security (email, voornaam, achternaam, roles) replaces `POST
/medewerkers`. It reuses `UserCreated` + `UserInvited` with the single-use 48 h
token (hash stored; event key is the normalized email) and `POST
/auth/password`. There is no email infrastructure: the response shows the
Beheerder a one-time invite link; a Beheerder can reissue (invalidating older
links). An existing email fails with `gebruiker_bestaat`; the Beheerder adds
the role to the existing Gebruiker.

**Hypotheekgever and Klant.** They stay distinct. Hypotheekgever gets an
optional `KlantSubjectId`, set only by an explicit link event, never by
email/name matching. An Adviseur may invite their own Hypotheekgever (a Dossier
they may edit; email required; Klant role only) through the request topic
`hypotheekgever-uitnodigingen` (HypotheekgeverId, email, voornaam, achternaam,
requesting Adviseur `SubjectId`). Security validates, creates or finds the
Gebruiker, adds the Klant role, creates the token, publishes `user-rollen` and a
link event; the invite link returns to the Adviseur via `UserInvited`. A
Gebruiker that already has Klant only gets the link event; a Hypotheekgever
already linked to a different `SubjectId` is rejected. Names are not synced.

**Migration.** Fresh start, no data migration: wipe Postgres, Redpanda and
Redis, regenerate Security's `InitialCreate` (and Adviseur/main host where the
model changes); Aanvragen and FinancielePositie (`EnsureCreated`) only need a
wipe. One coordinated cutover in this order: (1) Security role model, `role`
claims and login; (2) `user-rollen` and portal profiles; (3) portal guards and
removal of `medewerkers`, `ProvisionAdviseur`, `POST /medewerkers`, the
Medewerker entity and the stub `User` classes. Old sessions become invalid.
Carried-forward invariants: compacted `user-rollen` keyed by `SubjectId`;
Regiseur = `SubjectId`.

## Consequences

- Role changes are eventually consistent: a profile appears after the snapshot
  is consumed.
- `user-rollen`, the token claims and the Regiseur key are
  compatibility-sensitive contracts.
- Out of scope: email delivery, self-service forgot-password, AVG erasure,
  per-permission claims, data migration.
- Requires `GLOSSARY.md` terms Gebruiker, Profiel, Regiseur, Klant versus
  Hypotheekgever, and FlowChart updates for every affected service.

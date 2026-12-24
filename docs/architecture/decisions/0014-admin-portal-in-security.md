# ADR 0014: Admin portal for user management in Security

- Status: Accepted; implemented (steps 1–3)
- Date: 2026-12-24

### Implementatiestatus

The admin portal is implemented in `src/AsyncHypotheek.Security/Features/UI` and served at
`/beheer` (login portal `beheer`, Beheerder-gated, using `/auth/gebruikers`). The
Hoofdbeheerder comes from the AppHost parameters `hoofdbeheerder-email` and
`hoofdbeheerder-password` and, in production, the ExternalSecret
`asynchypotheek-hoofdbeheerder`. Gap: the invite link is not shown to the inviting Adviseur.

## Context

Role assignment moves to a Beheerder-operated admin portal
([ADR 0013](0013-gebruikers-rollen-en-profielen.md)). No admin portal exists.
Decided in
[Admin portal voor gebruikersbeheer](https://github.com/pmdevers/AsyncHypotheek/issues/73).

## Decision

- **Hosting:** the admin portal is a UI feature of the Security service
  (`Features/UI`, served under `/beheer` via the gateway). The role-management
  API is Security's own, so ADR 0001 and 0008 hold without exception. It is a
  standalone Vite app on the ADR 0008 stack (Bun, Vite, Vue, Tailwind,
  shadcn-vue, vue-router, vue-i18n nl) with no cross-portal navigation.
- **Authorization:** claims policy on `role` = `Beheerder`; login with
  `portal=beheer` succeeds only for Beheerders. A Beheerder cannot change their
  own roles. Any Beheerder may change roles of any non-system Gebruiker.
- **Hoofdbeheerder:** a real Security user upserted idempotently from
  configuration at startup (fixed `SubjectId`, email, name, password from
  config/secret, stored only as a hash and re-synced on change; a password
  change revokes its refresh sessions). Role `Beheerder` only, no portal
  profile, never a Regiseur, published on `user-rollen`, read-only and marked
  "systeem" (roles unchangeable, not deactivatable). Outside Development the
  service fails fast at startup when the configuration is missing; Development
  uses user secrets/Aspire parameters. Never in source.
- **v1 scope:** shell (login, navigation, role-gated routes) and Gebruikers:
  list/search by email, view roles and status, assign/remove roles,
  deactivate/reactivate, create-and-invite and reissue invite (ADR 0013).
  Dossier reassignment stays in the Adviseur portal.
- **Session:** reuse existing login, cookies and `/auth/me`.
- **Audit:** every role change or deactivation is a Security event on
  `user-events` (e.g. `RolesChanged` with the acting Beheerder's `SubjectId`);
  each change republishes the snapshot on `user-rollen`. No audit table or UI.
- **Cutover bridge:** the Beheerder-only role-management API ships in step 1 of
  the cutover (ADR 0013), before the portal UI exists.

## Consequences

- Security gains a frontend build and embedded `dist` (ADR 0008).
- The Hoofdbeheerder configuration is a startup requirement outside Development.
- Production Security replicas share a `ReadWriteMany` PVC on `nfs-client`,
  mounted at `/home/app/.aspnet/DataProtection-Keys`. This keeps ASP.NET Core
  Data Protection keys consistent across replicas and restarts so antiforgery
  tokens can be validated by any replica. Restrict access to the key volume
  and preserve it during redeployments; existing browser tokens must be
  refreshed when switching from container-local keys.

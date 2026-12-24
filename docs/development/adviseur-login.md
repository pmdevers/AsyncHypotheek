# Local Adviseur development flow

This guide covers local `Development`: invite an **Adviseur** through `/beheer`,
then log in as the Adviseur and verify access to a protected **Dossier**
operation through the Aspire gateway.

## Prerequisites

- .NET 10 SDK and the Aspire CLI
- Podman running locally
- [Local Hoofdbeheerder parameters](../../src/AsyncHypotheek.AppHost/README.md#hoofdbeheerder-and-admin-portal) configured

Start the application with:

```powershell
aspire run
```

Use the Aspire dashboard to obtain the current `gateway` URL and the URLs for
the `async-hypotheek` and `kafka` resources. Aspire resource URLs can change
between runs; do not hard-code them.

## Hoofdbeheerder and the `/beheer` admin portal

Security hosts an admin portal at `/beheer` through the gateway (login portal
`beheer`). Only Gebruikers with the Beheerder role can use it. It lists and
searches Gebruikers, assigns and removes roles, deactivates and reactivates
Gebruikers, creates a Gebruiker and shows a one-time invite link, and reissues an
invite (all through `/auth/gebruikers`).

## Invite a local Adviseur

1. Sign in at `/beheer` as a Beheerder.
2. Create a Gebruiker with the `Adviseur` role, then share the one-time invite link
   shown in the portal.
3. Open the link on the gateway origin and set a password of at least 12
   characters. Sign in to the Adviseur portal once the account is active.

There is no automatic Adviseur creation or password synchronization in
Development. Existing Adviseur accounts are unchanged.

## Verify protected access

The protected verification flow intentionally performs this asynchronous sequence:

1. Confirm unauthenticated `GET /api/dossiers` is rejected.
2. Obtain an antiforgery token and log in through the gateway.
3. Call `GET /api/me`; it returns `{ regiseurId }` for the authenticated Adviseur.
4. Create a disposable Hypotheekgever with `POST /api/hypotheekgevers`.
5. Poll until the Hypotheekgever is visible in the Adviseur read model.
6. Create a Dossier; the authenticated Adviseur becomes its Regiseur.
7. Poll `GET /api/dossiers/{id}` until it returns `200`.
8. Verify the Dossier belongs to the authenticated Adviseur and references the
   expected Hypotheekgever.

Treat timeouts, post-login `401`/`403` responses, projection errors, and
cross-scope visibility as failures. A `202 Accepted` means the event was
produced; it does not mean the read model is ready. The Adviseur API and the
Security policies authorize on `role` claims. Klant and Acceptant have no API or
UI screens yet, and the main service endpoints are legacy anonymous routes behind
the gateway; those are not yet guarded.

## Reset and safety

Local Hypotheekgevers and Dossiers remain until a full Aspire data reset. Follow
the reset procedure in `src/AsyncHypotheek.AppHost/README.md` and reset
Postgres and Redpanda together when rebuilding local state.

This flow is not a production provisioning or password-administration process.
Production users are created through `/beheer` and the invite workflow; the
Hoofdbeheerder comes from the `asynchypotheek-hoofdbeheerder` ExternalSecret.

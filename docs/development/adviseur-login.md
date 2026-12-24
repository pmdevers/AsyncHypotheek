# Local Adviseur development flow

This guide covers local `Development` only. It logs in with the seeded
**Adviseur** **Gebruiker**, shows how to reach the `/beheer` admin portal with
the **Hoofdbeheerder**, and verifies access to a protected **Dossier**
operation through the Aspire gateway.

## Prerequisites

- .NET 10 SDK and the Aspire CLI
- Podman running locally
- A running AsyncHypotheek AppHost

Start the application with:

```powershell
aspire run
```

Use the Aspire dashboard to obtain the current `gateway` URL and the URLs for
the `async-hypotheek` and `kafka` resources. Aspire resource URLs can change
between runs; do not hard-code them.

## Seeded Adviseur

The Development configuration (`Seed:Adviseur` in
`src/AsyncHypotheek.Security/appsettings.Development.json`) seeds this Adviseur:

- Email: `dev.adviseur@example.com`
- Name: `Dev Adviseur`

In Development, the `DevelopmentAdviseurPasswordSynchronizer` in Security
creates this Gebruiker when it does not exist yet (it produces a `UserCreated`
event) and keeps its password in sync through the normal `UserPasswordChanged`
event flow. The Adviseur portal builds its `AdviseurProfiel` from the
`user-rollen` snapshot asynchronously. Event production is at-least-once and the
projector ignores a repeated `UserCreated`, so restarts are safe.

Configure the password outside the repository with user secrets:

```powershell
dotnet user-secrets set "Seed:Adviseur:Password" "<your-development-password>" `
  --project src/AsyncHypotheek.Security
```

The password must contain at least 12 characters. Changing the configured value
updates the seeded user on the next startup. The password is never logged or
committed.

## Hoofdbeheerder and the `/beheer` admin portal

Security hosts an admin portal at `/beheer` through the gateway (login portal
`beheer`). Only Gebruikers with the Beheerder role can use it. It lists and
searches Gebruikers, assigns and removes roles, deactivates and reactivates
Gebruikers, creates a Gebruiker and shows a one-time invite link, and reissues an
invite (all through `/auth/gebruikers`).

The Hoofdbeheerder is configured through the AppHost parameters
`hoofdbeheerder-email` and `hoofdbeheerder-password` (secret), which Aspire passes
to Security as `Hoofdbeheerder__Email` and `Hoofdbeheerder__Password`. Set the
password outside source control:

```powershell
dotnet user-secrets set "Parameters:hoofdbeheerder-password" "<your-development-password>" `
  --project src/AsyncHypotheek.AppHost
```

Invite links are relative (`/wachtwoord?token=…`) and are served by the Adviseur
UI through the gateway; open the link on the gateway origin.

## Create another local Adviseur identity

Preferred: create a Gebruiker with the Adviseur role in `/beheer` and follow the
invite link. Alternatively, the Security service maps this endpoint only in
`Development`: `POST /auth/development/adviseurs`. Obtain the antiforgery token
first, then send the chosen email and password through the gateway:

```powershell
$gateway = "https://localhost:<gateway-https-port>"
$session = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$token = (Invoke-WebRequest "$gateway/auth/antiforgery/token" `
  -WebSession $session -SkipCertificateCheck).Content.Trim('"')

Invoke-RestMethod "$gateway/auth/development/adviseurs" `
  -Method Post `
  -ContentType "application/json" `
  -Headers @{ "X-XSRF-TOKEN" = $token } `
  -WebSession $session `
  -SkipCertificateCheck `
  -Body (@{
    email = "jane.jansen@example.com"
    password = "<your-development-password>"
    naam = "Jane Jansen"
  } | ConvertTo-Json)
```

The endpoint hashes the password in Security and returns `202 Accepted`.

`-SkipCertificateCheck` is only for a local HTTPS certificate that is not
trusted by the machine.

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

# Local Adviseur development flow

This guide covers local `Development` only. It provisions an **Adviseur**
**Gebruiker** from a **Medewerker** and verifies access to a protected
**Dossier** operation through the Aspire gateway.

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

The Development configuration seeds this Medewerker:

- Email: `dev.adviseur@example.com`
- Name: `Dev Adviseur`

Security consumes the Medewerker state and provisions the corresponding
Adviseur Gebruiker asynchronously. Configure the password outside the
repository with user secrets:

```powershell
dotnet user-secrets set "Seed:Adviseur:Password" "<your-development-password>" `
  --project src/AsyncHypotheek.Security
```

The password must contain at least 12 characters. In Development, Security
synchronizes this value through the normal `UserPasswordChanged` event flow.
Changing the configured value updates the seeded user on the next startup.
The password is never logged or committed.

## Create another local Adviseur identity

The Security service maps this endpoint only in `Development`:
`POST /auth/development/adviseurs`. Obtain the antiforgery token first, then
send the chosen email and password through the gateway:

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
It creates an identity only; it does not create a Medewerker or Dossier
relationship. Use the existing Medewerker/invite flow when that relationship
is required.

`-SkipCertificateCheck` is only for a local HTTPS certificate that is not
trusted by the machine.

## Verify protected access

Use the seeded Adviseur for the full Dossier verification flow. The development
endpoint creates an identity only; it does not create the corresponding
Medewerker/read-model state required by Dossier operations.

The protected verification flow intentionally performs this asynchronous sequence:

1. Confirm unauthenticated `GET /api/dossiers` is rejected.
2. Obtain an antiforgery token and log in through the gateway.
3. Create a disposable Hypotheekgever with `POST /api/hypotheekgevers`.
4. Poll until the Hypotheekgever is visible in the Adviseur read model.
5. Create a Dossier for the authenticated Medewerker.
6. Poll `GET /api/dossiers/{id}` until it returns `200`.
7. Verify the Dossier belongs to the authenticated Adviseur and references the
   expected Hypotheekgever.

Treat timeouts, post-login `401`/`403` responses, projection errors, and
cross-scope visibility as failures. A `202 Accepted` means the event was
produced; it does not mean the read model is ready.

## Reset and safety

Local Hypotheekgevers and Dossiers remain until a full Aspire data reset. Follow
the reset procedure in `src/AsyncHypotheek.AppHost/README.md` and reset
Postgres and Redpanda together when rebuilding local state.

This flow is not a production provisioning or password-administration process.
Production users require the normal invite and account-management workflow.

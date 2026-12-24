# AsyncHypotheek AppHost

The Aspire Dashboard uses `https://localhost:18888` with the AppHost's `https`
launch profile in Visual Studio or `dotnet run`, and with the Aspire CLI's
`https` profile. The dashboard login token can change on each restart.

The Aspire Redpanda v24.2.5 broker stores its data in the named container volume
`asynchypotheek-redpanda-v24-data`. Kafka API topics, retained messages, and
consumer offsets survive normal AppHost stops and starts on the same container
runtime. Kafka retention and topic configuration still apply; a volume is not a
backup. Removing the volume removes the stored data.

Redpanda Console v2.7.2 is hosted alongside the broker in the AppHost. The v24
broker uses a separate volume from the previous AppHost broker to avoid a data
downgrade; existing data is not copied automatically. The Compose Redpanda setup
also uses its own separate named volume.

## Greenfield Aanvragen

Set `Aanvragen__Enabled=true` in the AppHost environment before `aspire run`
to start the new Dossier workflow. This profile uses separate PostgreSQL,
Redpanda and Redis volumes and starts with its own data. It does not import, migrate
or reset the legacy environment.

Provide a stable `Parameters__postgres-password` through local secret
configuration when reusing the greenfield PostgreSQL volume across AppHost runs.
Also provide two distinct, stable secrets, `Parameters__aanvragen-portal-key`
and `Parameters__aanvragen-finance-key`, each containing 32 random bytes in
Base64. Aspire passes each key only to the pair of services that needs it.
PowerShell can generate a value with
`[Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))`.
Keep the keys outside version control and stable while replaying retained messages.

Use the [local Adviseur login flow](../../docs/development/adviseur-login.md) to
invite an Adviseur through `/beheer`, then log in as that Adviseur and create a
Hypotheekgever via the Adviseur API. The
Adviseur portal sends authenticated commands; a `202` acknowledges receipt,
not the business outcome. The main API's legacy Dossier routes and projector
are disabled in this profile. `dossiers` remains the Adviseur state feed.
See [the greenfield Adviseur flow](../AsyncHypotheek.Adviseur/README.md)
for preparing and linking a Financiering and reading a request outcome.

`dossier-aanvragen` contains the frozen version-1 submission, keyed by
`DossierId`. Only authorize the service accounts that require each topic:
Adviseur writes commands, Aanvragen writes Dossier state, outcomes, financing
requests and submissions, and Financiële Positie writes financing confirmations.
Signed command, confirmation, and portal-state messages authenticate their
producer pair; they do not encrypt Kafka traffic or replace topic ACLs.
Restrict readers as well; submissions and source streams contain personal data.
The locally provisioned broker is for trusted development use, not a secured
deployment configuration.

## Reset dev data

The Dossiernummer is issued by the main API's `DossierProjector` from the
partition and offset of the `DossierCreated` event (`{jaar}-{partitie+1}-{offset+1:D6}`);
`DossierCreated` no longer carries it, and `dossier-events` has 6 partitions
(set by the topic setup; the count must not change). Events from before this change
(with a `Dossiernummer` field, no `RegiseurId`) cannot be projected, and recreating
the topic renumbers dossiers. After pulling this change, reset Postgres and Redpanda
together (a partial reset leaves the read model and the topics out of sync):

1. Stop the AppHost.
2. Remove the Postgres data volume (or drop the `appdb` database).
3. Delete the Redpanda topics `dossier-events`, `dossiers` and `dossier-errors`
   (or remove the `asynchypotheek-redpanda-v24-data` volume).
4. Start the AppHost; the EF migrations recreate the schema (the old
   `DossiernummerTellers` counter table is dropped by migration `RemoveDossiernummerTeller`)
   and the topic setup recreates `dossier-events` with 6 partitions.

The Adviseur read model lives in its own Postgres database `adviseurdb`
(`AsyncHypotheekAdviseur`, `WithReference`/`WaitFor` on the `adviseur` resource;
the connection string is `ConnectionStrings:adviseurdb`). It is fully derived
from the `dossiers` and `hypotheekgevers` state topics and the `user-rollen` topic: to rebuild
it, drop the `AsyncHypotheekAdviseur` database and reset the consumer group
offsets of `adviseur` (or delete the group) so the topics are replayed from the
start; the migration recreates the schema on startup. The `adviseur` consumers
upsert idempotently, so replays are safe. Include it in "Reset dev data" above
when resetting Postgres.

The Developer workflow read model lives in `developerdb`
(`AsyncHypotheekDeveloper`) and is rebuilt from the Developer service's
migrations. It only observes the `user-events` and `user-errors` topics and is
effectively obsolete (ADR 0013 step 3); it can be deleted later.

## Hoofdbeheerder and admin portal

Security upserts the Hoofdbeheerder (ADR 0013) at startup from two AppHost
parameters: `hoofdbeheerder-email` and `hoofdbeheerder-password` (secret). They
reach the `security` resource as `Hoofdbeheerder__Email` and
`Hoofdbeheerder__Password`. From the repository root, store the local values with
`aspire secret set "Parameters:hoofdbeheerder-email" "<email>"` and
`aspire secret set "Parameters:hoofdbeheerder-password"` (prompts for the
password, at least 12 characters). In production the values come from the
`asynchypotheek-hoofdbeheerder` ExternalSecret. The Hoofdbeheerder logs in to the
admin portal at `/beheer` (login portal `beheer`).

## Gateway (single origin)

The `gateway` resource (`Aspire.Hosting.Yarp` `AddYarp`, runs as a container) is
the one origin for browser traffic ([ADR 0001](../../docs/architecture/decisions/0001-no-http-between-services.md),
decision ticket #11). Its URL is shown in the dashboard; no address is hard-coded.
It does not carry service-to-service traffic.

| Route | Match | Target |
| --- | --- | --- |
| Adviseur SSE | `/api/dossiers/stream` with `Accept: text/event-stream` | `adviseur` |
| Developer SSE | `/api/developer/workflows/realtime` with `Accept: text/event-stream` | `developer` |
| Auth | `/auth/{**catch-all}` (prefix kept) | `security` |
| Admin portal | `/beheer/{**catch-all}` | `security` |
| Developer API | `/api/developer/{**catch-all}` | `developer` |
| Portals | `/klant`, `/developer`, `/adviseur`, `/acceptant` and their subpaths | respective portal service |
| Default | `/{**catch-all}` (e.g. Adviseur `/api/*`) | `adviseur` |

Portal paths are forwarded unchanged and also work on the service's own address.
There is no portal or redirect at `/`. Developer's UI and API are available only in
Development and Testing. The SSE routes disable response buffering and compression,
use a 5 minute activity timeout, and set `Cache-Control: no-cache` and `X-Accel-Buffering: no`.

YARP adds `X-Forwarded-For/Proto/Host/Prefix` by default. Services only see the
real client IP once they enable forwarded-headers handling themselves (not done
here). Adviseur has `WithReference(security)` as the single permitted exception
(ADR 0001 amendment): it only supplies the base address for fetching the JWKS.

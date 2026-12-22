# Redis cache

Start the local cache with `docker compose -f tools/docker-compose.yaml up -d redis`.
When running Adviseur locally in the Development environment, it connects to
`localhost:6379`. Redis data is ephemeral and the port is exposed only on the
local machine.

To browse the cache, start Redis Insight with
`docker compose -f tools/docker-compose.yaml up -d redisinsight`, then open
`http://localhost:5540`. Add a Redis database using host `redis` and port
`6379` (no authentication for the local Compose service). Redis Insight
settings are persisted separately; Redis data remains ephemeral.

For other environments, configure `ConnectionStrings__Redis` with the Redis
connection string. An Adviseur container on the Compose default network can use
`redis:6379`. Use a secured Redis instance and appropriate connection settings
outside local development.

The app registers Redis as `IDistributedCache`; features must explicitly use
that service to cache data.

## Greenfield: prepare a Financiering and request an offer

With `Aanvragen:Enabled=true`, use the Adviseur UI to create a Dossier and open
its receipt page. Once it appears in the dossier list, copy its UUID from the
drawer URL (`/adviseur/dossiers/{dossierId}`). Use a Dossier you manage.

1. As the signed-in Adviseur, send
   `POST /api/dossiers/{dossierId}/financieringen/voorbereiden`. The technical
   route takes `{opzet}`. Adviseur generates `financieringId` from the
   server-namespaced request ID, so a retry uses the same financing ID and
   the caller cannot select an existing one. Example
   from the browser console on the Adviseur origin:

   ```js
   const dossierId = "<UUID from the dossier URL>"
   const key = crypto.randomUUID()
   const body = JSON.stringify({
     opzet: {
       totaalTeFinancieren: { bedrag: 150000, valuta: "EUR" },
       leningdelen: [{
         leningdeelId: crypto.randomUUID(),
         startdatum: "2027-01-01",
         looptijdInMaanden: 360,
         rentevasteperiodeInMaanden: 120,
         leenbedrag: { bedrag: 150000, valuta: "EUR" }
       }]
     }
   })
   const token = (await (await fetch("/auth/antiforgery/token")).text()).trim()
   const prepare = () => fetch(`/api/dossiers/${dossierId}/financieringen/voorbereiden`, {
     method: "POST",
     headers: {
       "Content-Type": "application/json",
       "X-XSRF-TOKEN": token,
       "Idempotency-Key": key
     },
     body
   })
   const receipt = await prepare()
   console.log(receipt.status, await receipt.json())
   ```

   After an ambiguous network error or `503`, run `prepare()` again with the
   **same** key and body (including the same leningdeel IDs). Do not regenerate
   the example variables for a transport retry. On `202` save the `verzoekId`.
2. Visit `/adviseur/verzoeken/{verzoekId}` or poll
   `GET /api/dossiers/verzoeken/{verzoekId}` with the same signed-in account.
   A `404` can mean the result is not available yet. An outcome with
   `geslaagd: true` and `code: "financiering-aangevraagd"` contains the
   `financieringId` to copy. It means preparation was queued; Financiële
   Positie confirms it asynchronously.
3. Paste that `financieringId` into the dossier drawer and select **Financiering
   koppelen** (`POST /api/dossiers/{id}/financieringen`, body `{financieringId}`).
   Inspect the receipt page. If it says the financing is not yet available,
   wait and submit **a new link request** with the **same financing ID**, not a
   new preparation request. After a successful link, paste the same ID and
   select **Offerte aanvragen** (`POST /api/dossiers/{id}/offerte-aanvragen`,
   same body). The receipt page confirms the business outcome separately
   from the `202` transport receipt.

The UI reuses the key while retrying an unacknowledged submission in the same
form. Once it gets a receipt, the next intentional submission gets a **new**
key, even if the parameters are identical or the original business outcome
was a refusal. API clients must follow the same distinction. For a failed
preparation, correct the input before creating a new request.

### Rebuild the outcome projection after Redis loss

Greenfield AppHost provisions the `asynchypotheek-aanvragen-greenfield-redis`
volume. Redis is a projection; Kafka `dossier-uitkomsten` is the rebuild
source. On an empty or restored Redis instance:

1. Stop **all Adviseur instances** in the affected consumer group; leave
   Kafka available. Verify the group name (default
   `asynchypotheek-adviseur-aanvragen`, override with `Kafka__Consumer__group.id`).
2. Run this with Redpanda's `rpk` from a network that can reach the same
   greenfield broker. `kafka:29092` is the in-network address in AppHost;
   use your actual broker address and security profile otherwise.

   ```sh
   rpk group seek asynchypotheek-adviseur-aanvragen --to start \
     --topics dossier-uitkomsten --allow-new-topics -X brokers=kafka:29092
   ```

   Do not reset the other state topics or the Aanvragen writer's consumer
   group. Restart Adviseur and wait for `dossier-uitkomsten` lag to reach zero
   (`rpk group describe asynchypotheek-adviseur-aanvragen -X brokers=kafka:29092`).
3. Verify a known receipt as its original requester. Replaying a request is
   not a substitute for restoring its outcome: Aanvragen deduplicates commands
   and need not republish a completed result. The rewind can only recover
   retained outcomes; configure `dossier-uitkomsten` with sufficient retention
   (or compact-only, keyed by `VerzoekId`) for the desired recovery window.

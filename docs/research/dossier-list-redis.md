# Research: Redis for a filterable Dossier list (issue #5, map #3)

Question: is the Redis-backed read model the Adviseur backend uses for Users suitable for listing and filtering Dossiers per Regiseur (`MedewerkerId`) with ordering?

Research only. No code or packages changed. No decision is made here.

## Facts from the repo (verified at HEAD `fa17c7e`)

### Repository abstraction in Adviseur
- `IRepository<T, TId>` has exactly `TryFindAsync(id)`, `Add`, `Delete`, and a default `DeleteAsync(id)`. No list, query, filter, or order operations. (`src/AsyncHypotheek.Adviseur/Domain/Abstractions/IRepository.cs`)
- `IUnitOfWork` offers `GetRepository<T,TId>()` and `SaveChangesAsync`. (`.../Domain/Abstractions/IUnitOfWork.cs`)
- `RedisUnitOfWork` implements it on `IDistributedCache` (`Microsoft.Extensions.Caching.StackExchangeRedis`). (`.../Infrastructure/Storage/RedisUnitOfWork.cs`)
  - `Add` does `SetStringAsync(key, JsonSerializer.Serialize(entity))`.
  - The key is `entity:{FullTypeName}:{escaped id}` (`CreateKey`), and the cache `InstanceName` prefix is `AsyncHypotheek.Adviseur:`.
  - Each entity is a plain string value (JSON blob). There are no hashes, sets, or sorted sets, and no secondary index.
  - `SaveChangesAsync` just runs queued actions one by one. It is not atomic and not a Redis transaction.
- `IDistributedCache` only has get/set/refresh/remove by key. It cannot scan, query or order. The only way to enumerate would be to bypass it (raw `StackExchange.Redis`, `SCAN`).
- Registration: `AddStackExchangeRedisCache` plus `AddScoped<IUnitOfWork, RedisUnitOfWork>()`. (`.../Infrastructure/InfrastructureExtensions.cs`)
- Packages: the Adviseur csproj references only `Microsoft.Extensions.Caching.StackExchangeRedis`. `Directory.Packages.props` has no direct `StackExchange.Redis`, RediSearch/NRedisStack, or EF Core entry for Adviseur. Npgsql EF Core 10.0.4 is in the central props and used by other services.
- Users usage: `StoreUsers` consumes the `users` topic and calls `repository.Add(user)`. `GetUsers` only does `TryFindAsync(userId)`. That is a pure key lookup. Nothing in the Users feature lists or filters. (`Features/Users/StoreUsers.cs`, `GetUsers.cs`)
- `User` implements `IIdentifiable<string>`. Dossier has no Adviseur-side type, and nothing in Adviseur consumes the `dossiers` topic.

### Dossier and the `dossiers` topic
- `Dossier` (`src/AsyncHypotheek/Domain/Entities/Dossier.cs`) has: `DossierId Id`, `MedewerkerId RegiseurId`, `HypotheekgeverId HypotheekgeverId`, `List<FinancieringId> Financieringen`, `MedewerkerId OfferteAangevraagdDoor`.
  - There is no created/updated timestamp, no status, and no name.
  - Any ordering therefore needs a field that does not exist yet (or ordering by id, if `DossierId` is time-sortable; this was not checked).
- `DossierProjector` (`src/AsyncHypotheek/Features/Dossiers/DossierProjector.cs`) is an `[AggregateProjector<DossierId, Dossier>]`. It reads `dossier-events` and emits the aggregate state to `StateTopic = "dossiers"` (errors go to `dossier-errors`).
  - The payload is the full `Dossier` state as JSON, keyed by `DossierId`.
  - Events: `DossierCreated` sets `RegiseurId`. `WijzigRegiseur` changes `RegiseurId`. `FinancieringToegevoegd` appends to `Financieringen`. `OfferteAangevraagd` sets `OfferteAangevraagdDoor`.
  - Reassigning the Regiseur means the old index entry must be removed and a new one added. A filter-by-Regiseur index must handle this move.
- The `dossiers` topic is also created in the AppHost (`src/AsyncHypotheek.AppHost/AppHost.cs:24`).

### Constraints from ADRs
- ADR 0001: no HTTP between services, Kafka only. A read model in Adviseur has to be fed by consuming the `dossiers` topic. Adviseur calling the `async-hypotheek` service's API is ruled out.
- ADR 0007: stack is .NET 10, MinimalKafka on Redpanda, EF Core with Npgsql, Redis. "Do not upgrade frameworks or packages as incidental cleanup." Adding a package (StackExchange.Redis directly, NRedisStack, Npgsql for Adviseur) is a visible stack change that needs an explicit decision.
- ADR 0009: Redis is already used as infrastructure for pub/sub (SSE fan-out) via `ConnectionStrings:Redis`. It is at-most-once and has no replay, which is irrelevant to the read model but shows Redis is a shared, non-durable-by-design resource in this repo.

### Aspire Redis
- `AppHost.cs:9-10`: `builder.AddRedis("redis").WithRedisInsight()`. The adviseur project references it (`AppHost.cs:61-66`). There is no Postgres database for Adviseur today (`appdb`, `securitydb`, `financielepositiedb` exist).
- Redis image: the Aspire hosting source on `main` pins `docker.io/library/redis` (tag `8.10` in that source, https://github.com/dotnet/aspire, `src/Aspire.Hosting.Redis/RedisContainerImageTags.cs`). The repo pins `Aspire.Hosting.Redis` 17.0.2. The default tag for that exact version was not verified.
  - It is the plain `redis` image, not `redis-stack`.
  - Whether the plain image has the Search module (FT.\*) enabled was not verified from a primary source. See "Gaps".

## Facts from Redis docs (primary)
- `SCAN` iterates the keyspace by cursor; it is O(1) per call and O(N) for a full iteration, where N is all keys. It has no ordering and no filtering other than a glob `MATCH` on key names, which is applied after the scan. https://redis.io/docs/latest/commands/scan/
  - Keys here are `entity:Type:id`, which contains no Regiseur, so a per-Regiseur filter would have to load and deserialize every Dossier.
- Redis Search provides secondary indexing on hash and JSON documents, a query language, sorting and aggregations. It is available in Redis Open Source, Redis Software and Redis Cloud, under RSALv2, SSPLv1 or AGPLv3. https://redis.io/docs/latest/develop/ai/search-and-query/
  - The licence is a point to check.
  - It indexes hash or JSON keys, not the plain string values `IDistributedCache` writes now.
- Sorted sets and sets are standard Redis data types. A hand-maintained index (set or sorted set per Regiseur) is possible, but is application code. https://redis.io/docs/latest/develop/data-types/sorted-sets/ (the page was found but its details were not read in depth).

## Options

| # | Option | What it needs | Pros | Cons / risks |
|---|--------|---------------|------|--------------|
| A | Extend current `IDistributedCache` repo (string blobs) | Nothing usable. List/filter is not expressible | None for this use case | Cannot list. Falls back to `SCAN` over all entities, with no order or filter. Not suitable. |
| B | Hand-built index in Redis: per-Regiseur sorted set (`regiseur:{id}:dossiers`, score = sort field) next to the blob | Raw `IConnectionMultiplexer`/StackExchange.Redis access (new direct package reference, or reuse of the transitive one), new repository members, index maintenance on `RegiseurId` change | No new infra. Cheap ordered range reads, paging via `ZRANGE`. Fits "Redis" in ADR 0007. | Application-maintained index. Not atomic across the blob and index writes unless done in a transaction or Lua script. Each new filter needs another index. Needs a sort field that Dossier lacks. Redis persistence/durability is a deployment concern. Bypasses `IDistributedCache` and the unit-of-work abstraction. |
| C | RediSearch / Redis Query Engine on JSON or hash | Search-enabled Redis (image to confirm), a client such as NRedisStack (new package), switching storage from string blobs to JSON or hash, index creation at startup | Real filter and sort (`FT.SEARCH` with filter on `RegiseurId`, `SORTBY`), extensible to more filters | New package, possible image change, licence review (RSAL/SSPL/AGPL), and a new abstraction. Largest departure from ADR 0007 stack. |
| D | Postgres read model in Adviseur (EF Core, Npgsql) fed from the `dossiers` topic | New `adviseurdb` in AppHost, EF Core + Npgsql refs in Adviseur (both already in the central stack and used by other services), migration, projector like the other services | Native filter/order/paging with SQL and an index on `(RegiseurId, sortcol)`. Transactions. Consistent with ADR 0007 and what other services use. No Redis-specific behaviour to learn. | More moving parts for Adviseur: a new DB, migration and EF context. Adviseur is currently Redis-only. |

All options are consistent with ADR 0001, since the data comes from the `dossiers` Kafka topic. The topic is a compacted-state stream (a full aggregate per key), so an idempotent upsert is natural for B, C and D.

## Open design points that apply to any option
- Ordering key: `Dossier` has no timestamp or status. The projector or events would need to add one, or the read model would store the Kafka message timestamp or a received-at time.
- Regiseur reassignment (`WijzigRegiseur`) must update the filter index. With a Postgres or RediSearch read model this is one upsert. With B it is a remove plus add.
- Redis durability: if Redis is configured without persistence, a read model lives only as long as Redis does. That is acceptable only if the model is rebuildable by replaying the `dossiers` topic (not verified for retention).

## Recommendation (for the owner to accept or reject)
Redis as it is used for Users (option A) is not suitable, because the abstraction is key lookup only. Of the remaining options, D (Postgres read model) has the least new technology and best matches the ADR 0007 stack for filtering and ordering. B is the lightest if the Adviseur should stay Redis-only and only one filter (Regiseur) and one ordering are needed. C is the most capable but needs a new package, an image check and a licence review. No change has been made. The choice is the owner's.

## Gaps and unverified points
- Whether the Aspire-provisioned Redis image (`Aspire.Hosting.Redis` 17.0.2 default tag) includes the Search module was not verified. A cheap check is to run `MODULE LIST` or `FT._LIST` against the AppHost Redis in Redis Insight.
- Whether `DossierId` values are time-sortable was not checked.
- Kafka retention or compaction of the `dossiers` topic (replay feasibility) was not checked.
- Redis persistence settings for the Aspire container were not checked.
- Sorted-set docs were only located, not read in depth.

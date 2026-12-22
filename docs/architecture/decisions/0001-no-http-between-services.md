# ADR 0001: No HTTP communication between services

- Status: Accepted (amended 2026-12-21: JWKS key-discovery exception)
- Date: 2026-12-20

## Context

AsyncHypotheek is an event-driven system. Services own their data and exchange
information through Kafka (Redpanda) topics: commands become events, projectors
build state topics, and state consumers feed read models and SSE channels.
Synchronous HTTP calls between services create runtime coupling (availability,
latency, cascading failures), bypass the event log, and conflict with the
accepted-then-processed-asynchronously model.

## Decision

No service calls another service over HTTP.

- Services communicate only through Kafka topics.
- A service that needs data owned by another service consumes that service's
  state or event topic and keeps its own local read model (database or Redis).
- Validation that depends on another service's data uses that local read model.
  If the data is not yet available, the outcome is handled asynchronously (for
  example an event on the `*-errors` topic), not by a blocking call.
- Browsers and external clients may still call a service's own HTTP API and its
  SSE endpoints. This decision covers service-to-service traffic only.
- Infrastructure access (database, Redis, Kafka) and the Aspire dashboard and
  telemetry exports are not service-to-service calls.

## Amendment 2026-12-21: JWKS key-discovery exception

Adviseur validates the access JWT locally with the keys Security publishes at
`GET /.well-known/jwks.json`. This is the only permitted service-to-service
HTTP call; it is limited to key discovery and no other HTTP between services
is allowed.

- Adviseur caches the keys, refetches on an unknown `kid` (rate-limited) and on
  a timer, and keeps validating from cache when Security is down.
- Rotation: publish the new key, sign with it after one token lifetime plus a
  margin, then retire the old key.
- The Security base address comes from configuration through
  `WithReference(security)` on Adviseur in the AppHost. This is the one
  documented exception to "no `WithReference` between services"; it is not
  hard-coded.
- Browser traffic goes through a YARP gateway in the AppHost. It routes `/auth/*`
  to Security, preserves service API paths, and sends `/klant`, `/developer`,
  `/adviseur`, `/acceptant` and their subpaths to the corresponding portal.
  The gateway proxies browser traffic only and is not service-to-service traffic.

## Consequences

- Services stay independently deployable and available; no `HttpClient`,
  `IHttpClientFactory` or service-discovery references to other services, and
  no `WithReference(<service>)` between service projects in the AppHost.
- Eventual consistency: local read models lag behind the owning service.
  Consumers must be idempotent and tolerate duplicates and reordering.
- Cross-service state contracts (topic name, key, value schema) become public
  contracts and must be versioned compatibly.
- Each consuming service stores a copy of the data it needs.

## Migration status

`AsyncHypotheek.FinancielePositie` no longer calls the main service over HTTP:
the `financiering` `HttpClient`, its `FinancieringService:BaseAddress` setting
and the AppHost reference to `hypotheek` were removed, and `CreateLeningdeel`
only validates and produces `LeningdeelCreated` to `leningdeel-events`.

Open gap: the existence of the referenced financiering is no longer checked.
Restore it by consuming the `financieringen` state topic into a local read
model in FinancielePositie and validating against it (or in the projector,
failing to `leningdeel-errors`).

# FinancielePositie: HTTP endpoints and Kafka consumers

Routes, consumers and projectors registered by `Configuration/MiddlewareConfig.cs`
and `Features/Leningdelen/Feature.cs`. Kafka processing is asynchronous; an
accepted HTTP request does not mean projection has completed. Services
communicate only through Kafka (ADR 0001); this service has no outgoing HTTP calls.

```mermaid
flowchart LR
    Client["HTTP client"]

    subgraph Leningdelen["Leningdelen"]
        LCreate["POST /api/leningdelen/"]
        LGet["GET /api/leningdelen/{leningdeelId:guid}"]
        LRealtime["GET /api/leningdelen/{leningdeelId:guid}/realtime (SSE)"]
        LEvents@{ shape: h-cyl, label: "leningdeel-events" }
        LProjector["LeningdeelProjector (consumer)"]
        LState@{ shape: h-cyl, label: "leningdelen" }
        LErrors@{ shape: h-cyl, label: "leningdeel-errors" }
        LConsumer["Leningdelen state consumer"]
        LChannel["EventChannel&lt;Leningdeel&gt;"]
        LStore["Leningdeel aggregate store"]
        LRepo["Leningdeel repository lookup"]
        LDb[("PostgreSQL / AsyncHypotheekFinancielePositie")]

        LCreate -->|"LeningdeelCreated after validation"| LEvents
        LEvents --> LProjector
        LProjector -->|"state"| LState
        LProjector -->|"error"| LErrors
        LProjector <--> LStore <--> LDb
        LGet --> LRepo --> LDb
        LState --> LConsumer --> LChannel -->|"filter by leningdeelId"| LRealtime
    end

    Client --> LCreate & LGet & LRealtime
```

- Other HTTP handling: `/ready`, `/startup`, `/liveness`, and `/health` (any
  method); `/alive` is development-only. OpenAPI
  (`GET /openapi/{documentName}.json`) and Scalar (`/openapi`) are available in
  development or testing.
- Leningdeel creation validates the request and produces an event without
  checking that the financiering exists (no cross-service HTTP, ADR 0001);
  acceptance does not guarantee projection has completed.
- The separate database is migrated at startup. No consumer is registered for
  `leningdeel-errors`.
- The leningdelen feature does not update the Financiering aggregate's
  `Leningdelen` collection in the main service.
- SSE channels buffer at most 100 messages per subscriber and drop the oldest
- `EventChannel<T>` broadcasts through Redis pub/sub (`ConnectionStrings:Redis`), so every service instance delivers every event to its SSE clients; delivery is at-most-once.
  messages when full; SSE is not a durable history. Projection storage and
  state-topic publication are not proven atomic, so a realtime update may be
  missed.
- Leningdeel routes follow the existing unauthenticated service configuration
  and need access control.

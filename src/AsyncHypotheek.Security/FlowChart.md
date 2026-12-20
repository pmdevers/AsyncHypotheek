# Security: HTTP endpoints and Kafka consumers

Routes, consumers and projectors registered by `Configuration/MiddlewareConfig.cs`
and `Features/Users/Feature.cs`. Kafka processing is asynchronous.

```mermaid
flowchart LR
    UEvents@{ shape: h-cyl, label: "user-events" }
    UProjector["UserProjector (consumer)"]
    UState@{ shape: h-cyl, label: "users" }
    UErrors@{ shape: h-cyl, label: "user-errors" }
    UStore["User aggregate store"]
    SecurityDB[("PostgreSQL / AsyncHypotheekSecurity")]

    UProjector --> UEvents
    UProjector -->|"state"| UState
    UProjector -->|"error"| UErrors
    UProjector <--> UStore <--> SecurityDB
```

- `user-events` is produced by the Adviseur service; `users` is consumed by the
  Adviseur and Klant services (see their `FlowChart.md`).
- No user HTTP routes are mapped. Other HTTP handling: `/ready`, `/startup`,
  `/liveness` (any method), and `antiforgery` token handling via
  `MapAntiForgery()`. OpenAPI and Scalar (`/openapi`) are mapped only in
  development or testing.
- No consumer is registered for `user-errors`.
- Projected users are stored in the service's own `AsyncHypotheekSecurity`
  database.

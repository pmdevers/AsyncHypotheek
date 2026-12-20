# Acceptant: HTTP endpoints and Kafka consumers

Health checks, the embedded UI (`MapUI()`, ADR 0008) and, in development or
testing, OpenAPI/Scalar are mapped by `Configuration/MiddlewareConfig.cs`. No
Kafka topics or consumers are registered.

```mermaid
flowchart LR
    Client["HTTP client"]
    Health["GET /ready, /startup, /liveness"]
    UI["Embedded UI static files + index.html fallback"]
    Client --> Health & UI
```

- `Features/Users/Feature.cs` defines `MapUsers()` with `POST /api/users/` and
  `GET /api/users/{userId}` backed by the Redis unit of work, but `MapUsers()`
  is not called in `MiddlewareConfig.cs`, so these routes are not active.
- OpenAPI (`GET /openapi/{documentName}.json`) and Scalar (`/openapi`) are
  mapped only in development or testing.

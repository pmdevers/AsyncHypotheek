# Developer workflow service

The workflow API is registered by `Configuration/MiddlewareConfig.cs`. The
service is intended for Development and Testing environments; the gateway
routes `/api/developer/*`, `/developer` and its subpaths to this service.

```mermaid
flowchart LR
    Client["HTTP client"]
    Client --> UI["GET /developer and subpaths: embedded UI"]
    subgraph Developer["Developer workflow"]
        Actions["GET /api/developer/actions"]
        Start["POST /api/developer/actions/adviseur-aanmaken"]
        Recent["GET /api/developer/workflows"]
        Detail["GET /api/developer/workflows/{workflowId}"]
        Reconcile["POST /api/developer/workflows/{workflowId}/reconcile"]
        Cleanup["POST /api/developer/workflows/cleanup"]
        Realtime["GET /api/developer/workflows/realtime (SSE)"]
        Service["DeveloperWorkflowService"]
        Channel["EventChannel&lt;DeveloperWorkflowUpdate&gt;"]
        Store["Developer workflow read model"]
        MedewerkerEvents@{ shape: h-cyl, label: "medewerker-events" }
        MedewerkerErrors@{ shape: h-cyl, label: "medewerker-errors" }
        UserEvents@{ shape: h-cyl, label: "user-events" }
        UserErrors@{ shape: h-cyl, label: "user-errors" }
        MedewerkerObserver["DeveloperWorkflowObserver (medewerker)"]
        UserObserver["DeveloperWorkflowObserver (user)"]
        Actions & Start & Recent & Detail & Reconcile & Cleanup --> Service
        Start -->|"MedewerkerCreated + workflow headers"| MedewerkerEvents
        MedewerkerEvents --> MedewerkerObserver --> Store
        MedewerkerErrors --> MedewerkerObserver --> Store
        UserEvents --> UserObserver --> Store
        UserErrors --> UserObserver --> Store
        Service <--> Store
        Store --> Channel --> Realtime
    end
    DB[("PostgreSQL / AsyncHypotheekDeveloper")]
    Store <--> DB
    Client --> Actions & Start & Recent & Detail & Reconcile & Cleanup & Realtime
```

The accepted start request only proves that the command was published. Event
observation is at-least-once and duplicate topic/offset pairs are ignored.
SSE uses the shared EventChannel and is not durable.

Planned (ADR 0013, not implemented): the `medewerker-events` / `medewerker-errors`
observers are removed with the Medewerker feature.

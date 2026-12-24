# Developer workflow service

The workflow API is registered by `Configuration/MiddlewareConfig.cs`. The
service is intended for Development and Testing environments; the gateway
routes `/api/developer/*`, `/developer` and its subpaths to this service.

```mermaid
flowchart LR
    Client["HTTP client"]
    Client --> UI["GET /developer and subpaths: embedded UI"]
    subgraph Developer["Developer workflow"]
        Recent["GET /api/developer/workflows"]
        Detail["GET /api/developer/workflows/{workflowId}"]
        Reconcile["POST /api/developer/workflows/{workflowId}/reconcile"]
        Cleanup["POST /api/developer/workflows/cleanup"]
        Realtime["GET /api/developer/workflows/realtime (SSE)"]
        Service["DeveloperWorkflowService"]
        Channel["EventChannel&lt;DeveloperWorkflowUpdate&gt;"]
        Store["Developer workflow read model"]
        UserEvents@{ shape: h-cyl, label: "user-events" }
        UserErrors@{ shape: h-cyl, label: "user-errors" }
        UserObserver["DeveloperWorkflowObserver (user)"]
        Recent & Detail & Reconcile & Cleanup --> Service
        UserEvents --> UserObserver --> Store
        UserErrors --> UserObserver --> Store
        Service <--> Store
        Store --> Channel --> Realtime
    end
    DB[("PostgreSQL / AsyncHypotheekDeveloper")]
    Store <--> DB
    Client --> Recent & Detail & Reconcile & Cleanup & Realtime
```

Event observation is at-least-once and duplicate topic/offset pairs are ignored.
SSE uses the shared EventChannel and is not durable.

The start action, the actions list and the observers of the removed
Adviseur-provisioning topics are gone since ADR 0013 step 3. The service
only observes `user-events` and `user-errors` and is effectively obsolete; delete
it in a later change.

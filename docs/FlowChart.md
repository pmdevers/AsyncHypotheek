# HTTP endpoints and Kafka consumers

The diagram shows the routes and consumers registered by the application. Kafka
processing is asynchronous; an accepted HTTP request does not mean projection has
completed.

```mermaid
flowchart LR
    Client["HTTP client"]

    subgraph Users["Users"]
        UCreate["POST /api/users/"]
        URename["POST /api/users/{userId}/change-username"]
        UGet["GET /api/users/{id}"]
        URealtime["GET /api/users/realtime (SSE)"]
        UEvents@{ shape: h-cyl, label: "user-events" }
        UProjector["UserProjector (consumer)"]
        UState@{ shape: h-cyl, label: "users" }
        UErrors@{ shape: h-cyl, label: "user-errors" }
        UConsumer["Users.Consumer.Handle"]
        UChannel["EventChannel&lt;User&gt;"]
        UStore["User aggregate store"]

        UCreate -->|"UserCreated"| UEvents
        URename -->|"UserNameChanged"| UEvents
        UEvents --> UProjector
        UProjector -->|"state"| UState
        UProjector -->|"error"| UErrors
        UProjector <--> UStore
        UGet --> UStore
        UState --> UConsumer --> UChannel --> URealtime
    end

    subgraph Dossiers["Dossiers"]
        DCreate["POST /api/dossiers/"]
        DChange["POST /api/dossiers/{dossierId}/wijzig-regiseur"]
        DGet["GET /api/dossiers/{dossierId:guid}"]
        DRealtime["GET /api/dossiers/{dossierId}/realtime (SSE)"]
        DEvents@{ shape: h-cyl, label: "dossier-events" }
        DProjector["DossierProjector (consumer)"]
        DState@{ shape: h-cyl, label: "dossiers" }
        DErrors@{ shape: h-cyl, label: "dossier-errors" }
        DConsumer["Dossiers.Realtime.ConsumeAsync"]
        DChannel["EventChannel&lt;Dossier&gt;"]
        DStore["Dossier aggregate store"]
        DRepo["Dossier repository lookup"]

        DCreate -->|"DossierCreated"| DEvents
        DChange -->|"WijzigRegiseur"| DEvents
        DEvents --> DProjector
        DProjector -->|"state"| DState
        DProjector -->|"error"| DErrors
        DProjector <--> DStore
        DGet --> DRepo
        DState --> DConsumer --> DChannel -->|"filter by dossierId"| DRealtime
    end

    subgraph Documents["Documents"]
        DocUpload["POST /documents/{UserId}"]
        DocGet["GET /documents/{documentId:guid}"]
        DocEvents@{ shape: h-cyl, label: "document-events" }
        DocProjector["DocumentProjector (consumer)"]
        DocState@{ shape: h-cyl, label: "documents" }
        DocErrors@{ shape: h-cyl, label: "document-errors" }
        DocStore["Document aggregate store"]
        DocRepo["Document repository lookup"]

        DocUpload -->|"DocumentUploaded"| DocEvents
        DocEvents --> DocProjector
        DocProjector -->|"state"| DocState
        DocProjector -->|"error"| DocErrors
        DocProjector <--> DocStore
        DocGet --> DocRepo
    end

    DB[("PostgreSQL / AppDbContext")]
    UStore <--> DB
    DStore <--> DB
    DRepo --> DB
    DocStore <--> DB
    DocRepo --> DB

    subgraph Other["Other HTTP routes"]
        Token["GET /antiforgery/token"]
        Ready["ANY /ready"]
        Startup["ANY /startup"]
        Live["ANY /liveness"]
        OpenApi["GET /openapi/{documentName}.json"]
        Scalar["/openapi (Scalar)"]
        Static["GET or HEAD embedded static files"]
        Fallback["Fallback: embedded index.html"]
    end

    Client --> UCreate & URename & UGet & URealtime
    Client --> DCreate & DChange & DGet & DRealtime
    Client --> DocUpload & DocGet
    Client --> Token & Ready & Startup & Live & OpenApi & Scalar & Static & Fallback
```

- OpenAPI and Scalar are mapped only in development or testing. Static files are
  served by middleware; unmatched non-file routes fall back to the UI.
- No consumer is registered for `documents` or `document-errors`.
- Document upload antiforgery validation is disabled in development and testing.
- Medewerker storage is configured, but the Medewerkers feature is not mapped;
  its endpoints and projector are not registered.
- The financing feature is not mapped, and its endpoint and consumer
  registrations are commented out.

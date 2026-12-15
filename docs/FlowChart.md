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

    subgraph Medewerkers["Medewerkers"]
        MCreate["POST /medewerkers/"]
        MGet["GET /medewerkers/{medewerkerId}"]
        MRealtime["GET /medewerkers/realtime (SSE)"]
        MEvents@{ shape: h-cyl, label: "medewerker-events" }
        MProjector["MedewerkerProjector (consumer)"]
        MState@{ shape: h-cyl, label: "medewerkers" }
        MErrors@{ shape: h-cyl, label: "medewerker-errors" }
        MConsumer["Medewerkers.Consumer.Handle"]
        MChannel["EventChannel&lt;Medewerker&gt;"]
        MStore["Medewerker aggregate store"]
        MRepo["Medewerker repository lookup"]

        MCreate -->|"MedewerkerCreated"| MEvents
        MEvents --> MProjector
        MProjector -->|"state"| MState
        MProjector -->|"error"| MErrors
        MProjector <--> MStore
        MGet --> MRepo
        MState --> MConsumer --> MChannel --> MRealtime
    end

    subgraph Dossiers["Dossiers"]
        DCreate["POST /api/dossiers/"]
        DChange["POST /api/dossiers/{dossierId}/wijzig-regiseur"]
        DOffer["POST /api/dossiers/{dossierId}/offerte-aanvragen"]
        DGet["GET /api/dossiers/{dossierId:guid}"]
        DRealtime["GET /api/dossiers/{dossierId}/realtime (SSE)"]
        DEvents@{ shape: h-cyl, label: "dossier-events" }
        Applications@{ shape: h-cyl, label: "aanvragen" }
        DProjector["DossierProjector (consumer)"]
        DState@{ shape: h-cyl, label: "dossiers" }
        DErrors@{ shape: h-cyl, label: "dossier-errors" }
        DConsumer["Dossiers.Realtime.ConsumeAsync"]
        DChannel["EventChannel&lt;Dossier&gt;"]
        DStore["Dossier aggregate store"]
        DRepo["Dossier repository lookup"]
        HRepo["Hypotheekgever repository lookup (unimplemented)"]
        FinancingRepo["Financiering repository lookup"]

        DCreate -->|"DossierCreated"| DEvents
        DChange -->|"WijzigRegiseur"| DEvents
        DOffer --> DRepo
        DOffer -.-> HRepo
        DOffer -.->|"unreachable"| FinancingRepo
        DOffer -.->|"unreachable: OfferteAangevraagd"| DEvents
        DOffer -.->|"unreachable: Aanvraag"| Applications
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
        DocRealtime["GET /documents/realtime (SSE)"]
        DocEvents@{ shape: h-cyl, label: "document-events" }
        DocProjector["DocumentProjector (consumer)"]
        DocState@{ shape: h-cyl, label: "documents" }
        DocErrors@{ shape: h-cyl, label: "document-errors" }
        DocConsumer["Documents.Consumer.Handle"]
        DocChannel["EventChannel&lt;Document&gt;"]
        DocStore["Document aggregate store"]
        DocRepo["Document repository lookup"]

        DocUpload -->|"DocumentUploaded"| DocEvents
        DocEvents --> DocProjector
        DocProjector -->|"state"| DocState
        DocProjector -->|"error"| DocErrors
        DocProjector <--> DocStore
        DocGet --> DocRepo
        DocState --> DocConsumer --> DocChannel --> DocRealtime
    end

    DB[("PostgreSQL / AppDbContext")]
    UStore <--> DB
    MStore <--> DB
    MRepo --> DB
    DStore <--> DB
    DRepo --> DB
    FinancingRepo --> DB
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
    Client --> MCreate & MGet & MRealtime
    Client --> DCreate & DChange & DOffer & DGet & DRealtime
    Client --> DocUpload & DocGet & DocRealtime
    Client --> Token & Ready & Startup & Live & OpenApi & Scalar & Static & Fallback
```

- OpenAPI and Scalar are mapped only in development or testing. Static files are
  served by middleware; unmatched non-file routes fall back to the UI.
- No consumers are registered for `user-errors`, `medewerker-errors`,
  `document-errors`, or `dossier-errors`.
- Document upload antiforgery validation is disabled in development and testing.
- Medewerker and Document projectors persist state and their registered consumers
  publish state updates to their corresponding realtime SSE endpoints.
- Financiering storage is configured, but the financing feature routes and
  projector are not registered. The dossier offer-request handler also requests
  a Hypotheekgever repository that AppDbContext does not implement, so it fails
  before its Financiering lookup or Kafka publishes. No consumer is registered
  for the `aanvragen` topic.

# HTTP endpoints and Kafka consumers

The diagram shows feature routes and consumers registered by the application.
Other HTTP routes are listed below. Kafka processing is asynchronous; an accepted
HTTP request does not mean projection has completed.

```mermaid
flowchart LR
    Client["HTTP client"]

    subgraph Users["Users"]
        UGet["GET /api/users/{userId} (Klant)"]
        URealtime["GET /api/users/{userId}/realtime (Klant, SSE)"]
        UEvents@{ shape: h-cyl, label: "user-events" }
        UProjector["Security UserProjector (consumer)"]
        UState@{ shape: h-cyl, label: "users" }
        UErrors@{ shape: h-cyl, label: "user-errors" }
        UConsumer["Klant users stream consumer"]
        UChannelConsumer["Klant users channel consumer"]
        UChannel["EventChannel&lt;User&gt;"]
        UStore["Security user aggregate store"]
        UCache["Klant Redis user repository"]

        UEvents --> UProjector
        UProjector -->|"state"| UState
        UProjector -->|"error"| UErrors
        UProjector <--> UStore
        UState --> UConsumer --> UCache
        UGet --> UCache
        UState --> UChannelConsumer --> UChannel -->|"filter by userId"| URealtime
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

    subgraph Hypotheekgevers["Hypotheekgevers"]
        HCreate["POST /hypotheekgevers/"]
        HGet["GET /hypotheekgevers/{hypotheekgeverId}"]
        HRealtime["GET /hypotheekgevers/realtime (SSE)"]
        HEvents@{ shape: h-cyl, label: "hypotheekgever-events" }
        HProjector["HypotheekgeverProjector (consumer)"]
        HState@{ shape: h-cyl, label: "hypotheekgevers" }
        HErrors@{ shape: h-cyl, label: "hypotheekgever-errors" }
        HConsumer["Hypotheekgevers.Consumer.Handle"]
        HChannel["EventChannel&lt;Hypotheekgever&gt;"]
        HStore["Hypotheekgever aggregate store"]
        HRepo["Hypotheekgever repository lookup"]

        HCreate -->|"HypotheekgeverCreated"| HEvents
        HEvents --> HProjector
        HProjector -->|"state"| HState
        HProjector -->|"error"| HErrors
        HProjector <--> HStore
        HGet --> HRepo
        HState --> HConsumer --> HChannel --> HRealtime
    end

    subgraph Financiering["Financiering"]
        FCreate["POST /api/financiering/"]
        FGet["GET /api/financiering/{financieringId}"]
        FRealtime["GET /api/financiering/realtime (SSE)"]
        FEvents@{ shape: h-cyl, label: "financiering-events" }
        FProjector["FinancieringProjector (consumer)"]
        FState@{ shape: h-cyl, label: "financiering" }
        FErrors@{ shape: h-cyl, label: "financiering-errors" }
        FConsumer["Financiering.Consumer.Handle"]
        FChannel["EventChannel&lt;Financiering&gt;"]
        FStore["Financiering aggregate store"]
        FRepo["Financiering repository lookup"]

        FCreate -->|"FinancieringCreated"| FEvents
        FEvents --> FProjector
        FProjector -->|"state"| FState
        FProjector -->|"error"| FErrors
        FProjector <--> FStore
        FGet --> FRepo
        FState --> FConsumer --> FChannel --> FRealtime
    end

    subgraph Leningdelen["Leningdelen / FinancielePositie"]
        LCreate["POST /api/leningdelen/"]
        LGet["GET /api/leningdelen/{leningdeelId:guid}"]
        LRealtime["GET /api/leningdelen/{leningdeelId:guid}/realtime (SSE)"]
        LHttp["Financiering HTTP client"]
        LEvents@{ shape: h-cyl, label: "leningdeel-events" }
        LProjector["LeningdeelProjector (consumer)"]
        LState@{ shape: h-cyl, label: "leningdelen" }
        LErrors@{ shape: h-cyl, label: "leningdeel-errors" }
        LConsumer["Leningdelen state consumer"]
        LChannel["EventChannel&lt;Leningdeel&gt;"]
        LStore["Leningdeel aggregate store"]
        LRepo["Leningdeel repository lookup"]
        LDb[("PostgreSQL / AsyncHypotheekFinancielePositie")]

        LCreate --> LHttp -->|"existence check"| FGet
        LCreate -->|"LeningdeelCreated after validation"| LEvents
        LEvents --> LProjector
        LProjector -->|"state"| LState
        LProjector -->|"error"| LErrors
        LProjector <--> LStore <--> LDb
        LGet --> LRepo --> LDb
        LState --> LConsumer --> LChannel -->|"filter by leningdeelId"| LRealtime
    end

    subgraph Dossiers["Dossiers"]
        DCreate["POST /api/dossiers/"]
        DChange["POST /api/dossiers/{dossierId}/wijzig-regiseur"]
        DAddFin["POST /api/dossiers/{dossierId}/financieringen"]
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

        DCreate -->|"DossierCreated"| DEvents
        DChange -->|"WijzigRegiseur"| DEvents
        DAddFin --> FRepo
        DAddFin -->|"FinancieringToegevoegd"| DEvents
        DOffer --> DRepo & MRepo & HRepo & FRepo
        DOffer -->|"OfferteAangevraagd"| DEvents
        DOffer -->|"Aanvraag"| Applications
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

    DB[("PostgreSQL / AsyncHypotheek")]
    SecurityDB[("PostgreSQL / AsyncHypotheekSecurity")]
    UStore <--> SecurityDB
    MStore <--> DB
    MRepo --> DB
    HStore <--> DB
    HRepo --> DB
    DStore <--> DB
    DRepo --> DB
    FStore <--> DB
    FRepo --> DB
    DocStore <--> DB
    DocRepo --> DB

    Client --> UGet & URealtime
    Client --> MCreate & MGet & MRealtime
    Client --> HCreate & HGet & HRealtime
    Client --> DCreate & DChange & DAddFin & DOffer & DGet & DRealtime
    Client --> FCreate & FGet & FRealtime
    Client --> LCreate & LGet & LRealtime
    Client --> DocUpload & DocGet & DocRealtime
```

- Other HTTP handling: `GET /antiforgery/token`, health checks at `/ready`,
  `/startup`, and `/liveness` (any method), embedded static files (GET or HEAD),
  and an index.html fallback for unmatched non-file routes. OpenAPI
  (`GET /openapi/{documentName}.json`) and Scalar (`/openapi`) are mapped only
  in development or testing.
- FinancielePositie maps `/ready`, `/startup`, `/liveness`, and `/health` (any
  method); `/alive` is development-only. OpenAPI (`GET /openapi/{documentName}.json`)
  and Scalar (`/openapi`) are available in development or testing. Leningdeel
  creation checks the existing financiering over HTTP before producing an event;
  acceptance does not guarantee projection has completed. Its separate database
  is migrated at startup. No consumer is registered for `leningdeel-errors`.
- Security consumes `user-events` and stores projected users in its own
  `AsyncHypotheekSecurity` database. Klant consumes `users` into Redis and its
  realtime channel. No user creation or rename HTTP routes are currently mapped.
- No consumers are registered for `user-errors`, `medewerker-errors`,
  `document-errors`, or `dossier-errors`.
- Document upload antiforgery validation is disabled in development and testing.
- Medewerker, Hypotheekgever, Financiering, and Document projectors persist state and their
  registered consumers publish state updates to their corresponding realtime SSE
  endpoints.
- The separate leningdelen feature does not update the existing Financiering
  aggregate's `Leningdelen` collection. No consumer is registered for `aanvragen`.
- SSE channels buffer at most 100 messages per subscriber and drop the oldest
  messages when full; SSE is not a durable history. Leningdeel projection storage
  and state-topic publication are not proven atomic, so a realtime update may be
  missed. Leningdeel routes currently follow the existing unauthenticated service
  configuration and need access control.

# AsyncHypotheek: HTTP endpoints and Kafka consumers

Routes, consumers and projectors registered by `Configuration/MiddlewareConfig.cs`
and the feature `Feature.cs` files. Kafka processing is asynchronous; an accepted
HTTP request does not mean projection has completed. Services communicate only
through Kafka (ADR 0001); this service has no outgoing HTTP calls to other services.

```mermaid
flowchart LR
    Client["HTTP client"]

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

        HCreate -->|"HypotheekgeverCreated (Voornaam, Achternaam)"| HEvents
        HProjector --> HEvents
        HProjector -->|"state"| HState
        HProjector -->|"error"| HErrors
        HProjector <--> HStore
        HGet --> HRepo
        HRealtime --> HChannel --> HConsumer --> HState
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
        FProjector --> FEvents
        FProjector -->|"state"| FState
        FProjector -->|"error"| FErrors
        FProjector <--> FStore
        FGet --> FRepo
        FRealtime --> FChannel --> FConsumer --> FState
    end

    subgraph Dossiers["Dossiers"]
        DCreate["Adviseur: POST /api/dossiers (extern)"]
        DChange["Adviseur: POST /api/dossiers/{dossierId}/regiseur (extern)"]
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

        DCreate -->|"DossierCreated (RegiseurId, AangemaaktOp, HypotheekgeverId)"| DEvents
        DChange -->|"WijzigRegiseur"| DEvents
        DAddFin --> FRepo
        DAddFin -->|"FinancieringToegevoegd"| DEvents
        DOffer --> DRepo & MRepo & HRepo & FRepo
        DOffer -->|"OfferteAangevraagd"| DEvents
        DOffer -->|"Aanvraag"| Applications
        DProjector --> DEvents
        DProjector -->|"state"| DState
        DProjector -->|"error"| DErrors
        DProjector <--> DStore
        DGet --> DRepo
        DRealtime -->|"filter by dossierId"| DChannel --> DConsumer --> DState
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
        DocProjector --> DocEvents
        DocProjector -->|"state"| DocState
        DocProjector -->|"error"| DocErrors
        DocProjector <--> DocStore
        DocGet --> DocRepo
        DocRealtime --> DocChannel --> DocConsumer --> DocState
    end

    DB[("PostgreSQL / AsyncHypotheek")]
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
    Client --> HCreate & HGet & HRealtime
    Client --> DCreate & DChange & DAddFin & DOffer & DGet & DRealtime
    Client --> FCreate & FGet & FRealtime
    Client --> DocUpload & DocGet & DocRealtime
```

- Other HTTP handling: `GET /antiforgery/token`, health checks at `/ready`,
  `/startup`, and `/liveness` (any method), and the default endpoints from
  `MapDefaultEndpoints()`. OpenAPI (`GET /openapi/{documentName}.json`) and
  Scalar (`/openapi`) are mapped only in development or testing.
- Hypotheekgever, Financiering, and Document projectors persist state and
  their registered consumers publish state updates to the corresponding realtime
  SSE endpoints.
- The Dossier branch in this diagram is registered only when `Aanvragen:Enabled` is false. In a greenfield Aanvragen installation the legacy projector, routes and SSE consumer are not registered; the authenticated Adviseur portal provides Dossier access.
- In legacy mode, `DossierCreated` is produced by Adviseur (`POST /api/dossiers`); the main API has no create route. The generated `DossierProjector` dispatch passes `KafkaContext` to the `DossierCreated` handler, which issues the Dossiernummer `{jaar}-{partitie+1}-{offset+1:D6}` from the partition and offset of the record on `dossier-events` (jaar from `AangemaaktOp`, Europe/Amsterdam). Deterministic on replay, unique per topic, gaps accepted. `dossier-events` has 6 partitions and the count must not change; topic recreation renumbers. The unique index on `Dossiernummer` stays as safety net. The event carries `HypotheekgeverId`, which the projector copies onto the Dossier state (`dossiers` topic).
- `Dossiernummer` is a shared value object in the legacy aggregate; the state topic, HTTP responses, and database still carry it as text.
- `POST /api/hypotheekgevers/` takes `Voornaam`/`Achternaam`; they travel in `HypotheekgeverCreated` and the `hypotheekgevers` state topic (additive: nullable, so older events/state still deserialize).
- No consumers are registered for `document-errors`, `dossier-errors`, or
  `aanvragen`.
- Document upload antiforgery validation is disabled in development and testing.
- SSE channels buffer at most 100 messages per subscriber and drop the oldest
- `EventChannel<T>` broadcasts through Redis pub/sub (`ConnectionStrings:Redis`), so every service instance delivers every event to its SSE clients; delivery is at-most-once.
  messages when full; SSE is not a durable history.
- Leningdelen are handled by the separate FinancielePositie service and do not
  update the Financiering aggregate's `Leningdelen` collection.

## Regiseur and Klant link (active, ADR 0013 steps 2–3)

- `Dossier.RegiseurId` is a `RegiseurId` (the Security `SubjectId`; was `OfferteAangevraagdDoor`); `DossierCreated.RegiseurId`,
  `WijzigRegiseur.RegiseurId` and the event `OfferteAangevraagd(RegiseurId)` carry it. `OfferteAanvragen` copies
  `Dossier.RegiseurId` into `OfferteAangevraagd`.
- Klant link: `LinkConsumer` consumes `hypotheekgever-koppelingen` (produced by Security after a valid invite; the topic
  name is a proposal) and re-emits `KlantGekoppeld(HypotheekgeverId, KlantSubjectId)` on `hypotheekgever-events` so
  `HypotheekgeverProjector` stays the single writer. `Hypotheekgever.KlantSubjectId` (nullable) is set only from this
  event: the same id again is idempotent, a different existing link or an unknown Hypotheekgever is rejected to
  `hypotheekgever-errors`. Invalid link messages are logged and skipped. This service does not consume `user-rollen`.
- Migrations were regenerated (`InitialCreate`, fresh-start rule): the main database must be recreated.
- Not yet guarded: the endpoints of this service are legacy anonymous routes behind the gateway; Klant and
  Acceptant have no API or UI screens yet.

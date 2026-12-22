# Financiële Positie: financieringsbevestiging

`Program.cs` roept `AddServiceConfigs` en `UseAppMiddleware` aan. De Kafka-stroom
in `Features/Financieringen/Feature.cs` is alleen actief met `Aanvragen:Enabled`.

```mermaid
flowchart LR
    subgraph Financieringen["Financieringen (Aanvragen:Enabled)"]
        Verzoeken@{ shape: h-cyl, label: "dossier-financieringsverzoeken" }
        Consumer["Consumer: valideer envelop en volledige financieringsopzet"]
        Db[("PostgreSQL / financielepositiedb: dossierbinding, versie en publicatiestatus")]
        Relay["BevestigingenPubliceren"]
        Beelden@{ shape: h-cyl, label: "dossier-financieringsbeelden" }

        Verzoeken -->|"FinancieringVoorDossier; sleutel: FinancieringId"| Consumer
        Consumer -->|"eenmalig vastleggen"| Db
        Db <-->|"lees wachtende bevestiging; markeer na Kafka-ack"| Relay
        Relay -->|"BevestigdeFinanciering; sleutel: FinancieringId"| Beelden
    end
```

- Aanvragen produceert de verzoeken en leest de bevestigingen. Toegang tot de
  topics moet bij de broker worden beperkt tot vertrouwde services. Er is geen
  HTTP-verkeer tussen de services.
- Een ongeldige envelop, een onvolledige opzet of een conflicterende binding
  leidt niet tot een nieuwe bevestiging. Een herhaald verzoek wijzigt niets en
  plant geen nieuwe publicatie. Er is geen foutentopic of intrekkingsverzoek.
- De consument commit de Kafka-offset pas na verwerking. De bevestiging en
  publicatie-intentie staan in dezelfde rij; de relay probeert na uitval
  opnieuw. Na een Kafka-ack maar vóór de databasecommit is een duplicaat
  mogelijk, met dezelfde `FinancieringId`, `Bronversie` en inhoud.
- HTTP: `/ready`, `/startup` en `/health` controleren toegang tot
  `dossierbindingen` als `Aanvragen:Enabled` aan staat. `/liveness` en
  `/alive` controleren alleen het proces; `/alive` is development-only.
  OpenAPI (`GET /openapi/{documentName}.json`) en Scalar
  (`/openapi`) zijn beschikbaar in Development en Testing. Er zijn geen
  financieringsroutes.

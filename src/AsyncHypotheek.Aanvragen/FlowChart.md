# Aanvragen

```mermaid
flowchart LR
    verzoeken@{ shape: h-cyl, label: "dossier-verzoeken" }
    medewerker@{ shape: h-cyl, label: "medewerkers" }
    hypotheekgever@{ shape: h-cyl, label: "hypotheekgevers" }
    financieringsbeeld@{ shape: h-cyl, label: "dossier-financieringsbeelden" }
    aanvragen@{ shape: h-cyl, label: "dossier-aanvragen" }
    stand@{ shape: h-cyl, label: "dossiers" }
    uitkomsten@{ shape: h-cyl, label: "dossier-uitkomsten" }
    financieringsverzoek@{ shape: h-cyl, label: "dossier-financieringsverzoeken" }

    subgraph service["Aanvragen"]
        besluiten["Dossierverwerking: autorisatie en dossieracties"]
        bronnen["Bronprojecties: betrokkenen en bevestigde financiële versies"]
        relais["Outboxrelay: herlevering tot Kafka bevestigt"]
        db[("PostgreSQL: aanvragendb (dossiers, inbox, bronstanden, outbox)")]
        gereed["GET /ready, /startup, /health"]
        live["GET /liveness; GET /alive (Development)"]
    end

    verzoeken --> besluiten
    medewerker --> bronnen
    hypotheekgever --> bronnen
    financieringsbeeld --> bronnen
    bronnen <--> db
    besluiten <-->|Beslissing, inbox-uitkomst en outbox in één transactie| db
    relais <-->|Vastgelegde berichten en aflevermarkering| db
    relais -->|DossierId| aanvragen
    relais -->|DossierId| stand
    relais -->|VerzoekId| uitkomsten
    relais -->|FinancieringId| financieringsverzoek
    gereed -->|Alleen aanwezigheid schema| db
```

- Adviseur levert geaccepteerde verzoeken via Kafka. De uitkomst wordt apart
  gepubliceerd; acceptatie is geen indiening. Financiële Positie bevestigt de
  Dossierbinding en financieringsgegevens; Aanvragen koppelt niet automatisch.
- Het Dossierbeeld wordt bevroren in dezelfde transactie die de indiening
  vastlegt. Kafka kan het beeld opnieuw afleveren; afnemers ontdubbelen op
  `DossierId`. De uitkomst meldt de zakelijke beslissing, niet dat een afnemer
  het beeld al heeft verwerkt.
- Bij herhaling door dezelfde actor van exact hetzelfde verzoek zet
  Aanvragen alleen de opgeslagen inbox-uitkomst opnieuw in de outbox als die
  niet meer openstaat. Een afwijkend verzoek krijgt geen eerdere uitkomst.
- Geen HTTP-domeinroutes, legacy-import of publicatie naar `aanvragen`.
  De operationele HTTP-routes tonen alleen gezondheid en schema-gereedheid.

## Gepland: Regiseur zonder Medewerker (niet geïmplementeerd)

Volgens [ADR 0013](../../docs/architecture/decisions/0013-gebruikers-rollen-en-profielen.md)
vervangt de bron `medewerkers` (hierboven) het Medewerker-gegeven door een Regiseur-snapshot
(`SubjectId`, naam, email) uit het lokale `AdviseurProfiel`. `OfferteAanvragen` wordt
afgewezen als de Regiseur inactief is. Het diagram blijft de actieve situatie tot de cutover.

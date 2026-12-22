# ADR 0012: Transactional Dossier publication

- Status: Accepted
- Date: 2026-12-22

## Context

In the legacy offer flow, the Dossier status and the Kafka publication are two
independent writes. A crash can record a submission without publishing its
Dossierbeeld. Rebuilding the payload on a retry could use different source
data. [Wayfinder: Aanvragen en het Dossier](https://github.com/pmdevers/AsyncHypotheek/issues/54)
requires one business submission with a fixed Dossierbeeld.

## Decision

Keep the asynchronous command and local state model of ADR 0002. For
**Offerte aanvragen**, Aanvragen stores the status change, immutable
version-1 Dossierbeeld and publication intent in the same PostgreSQL
transaction. The relay publishes the stored value to `dossier-aanvragen`
keyed by `DossierId`, and marks delivery only after Kafka acknowledgment.
Apply the same durability rule to confirmations from Financiële Positie,
so a source commit never depends on an inline Kafka send for recovery.

Use the newest locally confirmed source data, without synchronous
cross-service validation. Run the new writer only in a greenfield setup;
this implementation does not migrate existing Dossiers.

## Consequences

`OfferteAangevraagd` means submitted, not yet necessarily published. The
relay can publish a duplicate after an unknown send outcome; consumers
deduplicate durably by `DossierId`. Pending delivery is visible to
operators and never rolls back the Dossier status.

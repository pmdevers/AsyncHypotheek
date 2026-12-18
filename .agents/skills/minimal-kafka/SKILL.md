---
name: minimal-kafka
description: MinimalKafka messaging conventions for the AsyncHypotheek repository. Read when changing or reviewing this area.
---

# MinimalKafka

## Purpose
Guide changes using the repository's existing MinimalKafka integration and conventions.

## Mandatory discovery
Inspect the actual package reference/version, producer and consumer examples, registration APIs, serialization, key/value binding, topic naming, configuration, and tests. Do not assume API names from a different MinimalKafka release.

## Design checklist
- Message key and value types and serialization compatibility.
- Topic naming and ownership.
- Consumer group identity and concurrency.
- At-least-once delivery and idempotent handling.
- Retry, poison-message, and dead-letter behavior if supported.
- Cancellation and graceful shutdown.
- Observability without sensitive payload logging.
- Contract evolution and compatibility with deployed consumers.

## Implementation
1. Reuse the exact registration and handler patterns already present.
2. Keep handlers focused and delegate business rules to the established application/domain boundary.
3. Make duplicate processing safe where the workflow can be redelivered.
4. Treat key selection and partition ordering as domain-relevant decisions.
5. Add tests for success, invalid input, duplicates, and failure/retry behavior as appropriate.

## Do not
- Claim exactly-once processing without end-to-end proof.
- Change topic, key, payload, or consumer-group semantics casually.
- Introduce another Kafka abstraction beside MinimalKafka without an ADR.

## Canonical examples (inspected on 2026-12-18; `main` at `45d035501b2d4c0cc23946c3d4f4372b0cb5e97e`)
- `Directory.Packages.props` — `MinimalKafka` and `MinimalKafka.Dashboard` are pinned to `0.19.0-alpha002`.
- `src/AsyncHypotheek/Configuration/ServicesConfig.cs` — Kafka configuration, JSON value-object converter, claim check, dashboard, and event channels.
- `src/AsyncHypotheek/Features/Dossiers/CreateDossier.cs` — producer usage and command publication.
- `src/AsyncHypotheek/Features/Dossiers/Feature.cs` — topic and projector registration.
- `src/AsyncHypotheek/Features/Dossiers/DossierProjector.cs` — aggregate event application.
- `src/AsyncHypotheek/Infrastructure/Kafka/AggregateStore.cs` — persistence of aggregate state and Kafka offset.
- `src/AsyncHypotheek.AppHost/AppHost.cs` — Redpanda resource and initial topic creation.

The package is an alpha version. Verify API and semantics against this pinned version and the implementation; do not infer delivery guarantees from the topic/projector shape alone.
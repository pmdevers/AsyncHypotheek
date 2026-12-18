---
name: event-projectors
description: Event projector and read-model patterns for the AsyncHypotheek repository. Read when changing or reviewing this area.
---

# Event Projectors

## Purpose
Guide changes to event-driven projections and derived application state.

## Mandatory discovery
Trace the event source, event contract, consumer, projector, persistence transaction, replay/rebuild mechanism, and downstream readers. Identify the real consistency guarantees.

## Checklist
- Are events immutable facts or commands?
- Can the same event be delivered more than once?
- What establishes ordering and aggregate identity?
- Is projection update atomic with checkpoint/offset handling?
- How are schema versions handled?
- What happens when an event is malformed or cannot be applied?
- Can a projection be rebuilt, and what is the operational procedure?
- How stale may a read model be?

## Implementation
- Follow the existing projector lifecycle and storage abstraction.
- Make event application deterministic where possible.
- Ensure duplicate handling and concurrency behavior are explicit.
- Preserve replay compatibility.
- Add tests for ordering, duplicates, invalid events, and projection state.

## Do not
- Assume event delivery order beyond what the broker and partitioning guarantee.
- Update a projection without understanding offset/transaction semantics.
- Introduce a new event envelope or versioning scheme without review.

## Canonical examples (inspected on 2026-12-18; `main` at `45d035501b2d4c0cc23946c3d4f4372b0cb5e97e`)
- `src/AsyncHypotheek/Features/Dossiers/DossierProjector.cs` — aggregate projector and event application.
- `src/AsyncHypotheek/Features/Dossiers/Feature.cs` — `MapProjector` and topic registration.
- `src/AsyncHypotheek/Infrastructure/Kafka/AggregateStore.cs` — EF Core aggregate store and persisted Kafka offset guard.
- `src/AsyncHypotheek/Infrastructure/Storage/AppDbContext.cs` — aggregate DbSets and repository implementations.
- `src/AsyncHypotheek.Security/Features/Users/UserProjector.cs` and `src/AsyncHypotheek.Security/Infrastructure/Kafka/AggregateStore.cs` — security user projection and its separate store.
- `docs/Streaming.md` — documented command/state/error stream model.

No test project or projector tests were present in the inspected solution tree. Verify MinimalKafka's actual delivery, transaction, retry, and replay semantics before asserting guarantees.
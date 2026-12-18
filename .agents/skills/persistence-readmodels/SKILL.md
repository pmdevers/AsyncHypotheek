---
name: persistence-readmodels
description: Persistence and read-model patterns for the AsyncHypotheek repository. Read when changing or reviewing this area.
---

# Persistence and Read Models

## Purpose
Keep write-side persistence and read-side projections consistent with the current solution.

## Mandatory discovery
Inspect actual DbContexts, mappings, migrations, transaction boundaries, repositories/stores, Redis usage, cache invalidation, and test fixtures. Confirm which store is authoritative for each datum.

## Checklist
- Transaction and concurrency boundaries.
- Optimistic concurrency and retry behavior.
- Migration deployment and rollback safety.
- Idempotency under repeated message handling.
- Read-model freshness and eventual consistency.
- Cache invalidation and stale data behavior.
- Query performance, indexes, and pagination.
- Data retention and privacy requirements.

## Rules
- Follow existing persistence abstractions.
- Avoid generic repository wrappers over EF Core unless already part of the design.
- Do not silently alter schema or migration behavior.
- Keep Redis/cache state rebuildable if that is the established architecture.
- Test persistence behavior against the same provider semantics relied upon in production.

## Canonical examples (inspected on 2026-12-18; `main` at `45d035501b2d4c0cc23946c3d4f4372b0cb5e97e`)
- `src/AsyncHypotheek/Infrastructure/Storage/AppDbContext.cs` — EF Core aggregate DbSets and repository implementations.
- `src/AsyncHypotheek/Infrastructure/Kafka/AggregateStore.cs` — aggregate state persistence and offset checks.
- `src/AsyncHypotheek/Infrastructure/Storage/Configurations/` — EF Core entity configurations.
- `src/AsyncHypotheek/Infrastructure/Storage/Migrations/` — application database migrations.
- `src/AsyncHypotheek.Security/Infrastructure/Storage/AppDbContext.cs` and `src/AsyncHypotheek.Security/Infrastructure/Kafka/AggregateStore.cs` — separate security database and projection store.
- `src/AsyncHypotheek.Klant/Infrastructure/Storage/RedisUnitOfWork.cs` — Redis-backed repository/read model implementation.
- `src/AsyncHypotheek.AppHost/AppHost.cs` — PostgreSQL and Redis resource declarations.

Do not treat Redis as the universal source of truth: establish the authority and rebuild path for each model. No persistence integration tests were present in the inspected solution tree.
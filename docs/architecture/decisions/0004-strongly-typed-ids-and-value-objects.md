# ADR 0004: Strongly typed IDs and value objects

- Status: Accepted
- Date: 2026-12-20

## Decision
Identifiers are `[GenerateId] readonly partial record struct XId`, implemented by
the Roslyn generator in `AsyncHypotheek.Generators`. Domain quantities use value
objects such as `Months` instead of primitives.

## Consequences
- Keys and route values must convert explicitly (e.g. `Guid` route parameter to
  `XId`); Kafka keys are the typed ID, not `Guid`.
- Generator changes must keep output deterministic (see the `source-generators`
  skill).

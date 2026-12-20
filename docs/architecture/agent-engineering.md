# AsyncHypotheek Agent Engineering

## Purpose

This document defines how AI agents contribute to AsyncHypotheek without replacing its existing architecture or engineering judgment.

## Operating model

| Role | Responsibility | May implement? |
|---|---|---:|
| Solution Architect | Cross-cutting design, boundaries, ADRs | Only when explicitly assigned |
| .NET Developer | Application and domain implementation | Yes |
| Aspire Engineer | AppHost and orchestration | Yes |
| Data & Integration Engineer | Persistence, messaging, projections | Yes |
| Test Engineer | Test strategy and TUnit implementation | Yes |
| Code Reviewer | Independent quality review | No, unless separately requested |

Agents are specialized perspectives, not independent authorities. The task owner remains responsible for coordinating changes and resolving conflicting recommendations.

## Delegation boundaries

- Delegate discovery and review freely when the scope is clear.
- Give implementation agents bounded tasks with explicit files/projects and acceptance criteria.
- Avoid concurrent writes to the same files or shared contracts.
- Have the reviewer inspect the resulting diff independently.
- Escalate architecture, security, data migration, and contract changes.

## Pattern governance

A skill is a documented implementation playbook, not an instruction to force a pattern everywhere.

Each skill should contain:
1. Purpose and applicability.
2. When not to use it.
3. Mandatory source discovery.
4. Repository-specific rules.
5. Failure modes and trade-offs.
6. Testing and validation.
7. Canonical source paths.
8. Last verified date and relevant framework/package version where useful.

### Pattern lifecycle

1. Discover repeated implementation in the codebase.
2. Select a canonical example and explain why it is representative.
3. Document the pattern and counterexamples.
4. Validate it with an architect/reviewer.
5. Apply it to new work.
6. Update it when code or framework versions change.

Do not turn a one-off implementation into a universal pattern without evidence.

## Architecture documentation

Keep architecture documentation aligned with the implementation. Prefer updating the existing diagrams and documents over creating duplicate sources of truth. Material decisions should use the repository's existing ADR convention; if none exists, propose one before introducing it.

## TUnit adoption

TUnit is the chosen convention for new and extended tests. Existing test projects and runners must be inspected first. Framework migration is a separate, explicitly scoped task.

## Maintenance

Review the agent system when:
- Target framework or Aspire major version changes.
- Messaging or persistence infrastructure changes.
- A canonical pattern is refactored.
- CI/test runner behavior changes.
- Security boundaries or identity flows change.

A skill that no longer matches the source must be corrected or marked stale.


## Repository-specific baseline

- Runtime projects target .NET 10; `Directory.Build.props` sets C# 14 and nullable reference types.
- `src/AsyncHypotheek.AppHost/AppHost.cs` owns local PostgreSQL, Redis, Redpanda and project wiring.
- `src/AsyncHypotheek/Configuration/MiddlewareConfig.cs` explicitly maps the main application's features.
- MinimalKafka is centrally pinned to `0.19.0-alpha002`; verify that exact version's APIs and semantics.
- Aggregate state is persisted through EF Core stores; Klant also has a Redis-backed repository/read model.
- SSE is delivered through shared event channels and `Results.ServerSentEvents`.
- TUnit is a selected future convention, not a configured test runner at the inspected baseline.
- Keep the affected service's `FlowChart.md` synchronized under the existing root instruction.

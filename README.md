# AsyncHypotheek Agent Engineering System

Repository-aware GitHub Copilot agents and reusable engineering skills for AsyncHypotheek.

## Repository baseline

This configuration was prepared against `main` at `45d035501b2d4c0cc23946c3d4f4372b0cb5e97e` on 2026-12-18. It preserves the current architecture and existing `AGENTS.md` flowchart-maintenance requirements.

Verified baseline: .NET 10 / C# 14; Aspire AppHost; PostgreSQL; Redis; Redpanda; MinimalKafka `0.19.0-alpha002`; explicit feature registration; aggregate projectors with EF Core storage; SSE via event channels; a Roslyn incremental source generator; and a separate Security service/database.

## Contents

- `AGENTS.md`: repository-wide rules, including the original flowchart-maintenance policy.
- `.github/agents/`: specialized GitHub Copilot agents (architect, .NET developer, Aspire engineer, data/integration engineer, test engineer, code reviewer).
- `.agents/skills/`: on-demand playbooks with canonical source paths and known verification gaps.
- `docs/architecture/agent-engineering.md`: delegation and governance model.
- `docs/architecture/pattern-catalog.md`: source-grounded pattern inventory and verification record.

## Important constraints

- Preserve existing application architecture and public contracts by default.
- Keep each service's `FlowChart.md` (in its project root) current when HTTP routes, Kafka topics/consumers, projectors, or related data flows change. Its specific maintenance rules remain in `AGENTS.md`.
- TUnit is the selected convention for new tests, but no TUnit package, test project, or CI workflow was found at the inspected baseline. Establish and verify the runner before authoring test suites.
- Aspire SDK/package alignment needs checking: AppHost declares SDK `13.4.3`, while central Aspire Hosting package versions are `13.6.5`.
- Security service separation is visible, but a complete authentication/authorization policy flow has not been established by the inspected files.

## Adoption

Start with read-only discovery/review tasks. For implementation, use a dedicated branch and require an independent review. Keep skills updated when canonical implementations or package versions change. Never claim a build or test passed unless it was actually run.

## Realtime through the gateway

The Adviseur Dossier stream (`GET /api/dossiers/stream`) reaches the browser through the YARP gateway route that
matches `Accept: text/event-stream` (native `EventSource` sends it), which disables buffering and compression for
SSE. That route sends *every* event-stream request to Adviseur, so a future SSE endpoint on another service under
the same origin would need a path match instead. Matching `/api/dossiers/stream` explicitly would be more precise;
the header match is left as is because it works for the current single SSE endpoint.

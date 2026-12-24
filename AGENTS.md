# Project map and commands

Solution: `AsyncHypotheek.slnx`. Each domain service has `Configuration`, `Domain`,
`Features` (vertical slices registered via `Feature.cs`) and `Infrastructure`.

| Project | Role |
| --- | --- |
| `src/AsyncHypotheek` | Main API/UI host (`Configuration/MiddlewareConfig.cs`) |
| `src/AsyncHypotheek.FinancielePositie` | Domain service: Financieringen, Leningdelen |
| `src/AsyncHypotheek.Aanvragen` | Domain service: Dossiers and offer submissions (greenfield) |
| `src/AsyncHypotheek.Security` | Identity/security domain service (template for new domains) |
| `src/AsyncHypotheek.Acceptant`, `.Adviseur`, `.Klant` | Portals |
| `src/AsyncHypotheek.Shared` | Shared domain and feature code |
| `src/AsyncHypotheek.Generators` | Roslyn source generators |
| `src/AsyncHypotheek.ServiceDefaults` | Shared Aspire/OpenTelemetry defaults |
| `src/AsyncHypotheek.AppHost` | Aspire orchestration (Postgres, Redpanda, services) |

- Build: `dotnet build AsyncHypotheek.slnx`
- Test (TUnit): `dotnet test test/AsyncHypotheek.FinancielePositie.Tests`
- Run everything: `aspire run` (uses `aspire.config.json`) or
  `dotnet run --project src/AsyncHypotheek.AppHost`; dashboard at
  `https://localhost:18888`. Requires a container runtime (Postgres, Redpanda).
  See `src/AsyncHypotheek.AppHost/README.md`.
- Skills: `.agents/skills` (conventions) and `.github/skills` (scaffolding);
  custom agents in `.github/agents`.

# Repository conventions

Conventions are recorded as ADRs in
[docs/architecture/decisions](docs/architecture/decisions/README.md). Read the
relevant ADR before changing that area, and add or supersede an ADR when a
convention changes.

- [0001](docs/architecture/decisions/0001-no-http-between-services.md) No HTTP between services; Kafka only
- [0002](docs/architecture/decisions/0002-event-driven-aggregate-flow.md) Event-driven aggregate flow, topics, projectors
- [0003](docs/architecture/decisions/0003-vertical-feature-slices.md) Feature slices, routing, service layout
- [0004](docs/architecture/decisions/0004-strongly-typed-ids-and-value-objects.md) Strongly typed IDs and value objects
- [0005](docs/architecture/decisions/0005-dutch-domain-language.md) Dutch domain language
- [0006](docs/architecture/decisions/0006-testing-conventions.md) Testing conventions
- [0007](docs/architecture/decisions/0007-technology-stack-and-build-hygiene.md) Stack and build hygiene
- [0008](docs/architecture/decisions/0008-frontend-technology-and-embedding.md) Frontends: Bun, Vite, Vitest, Tailwind, shadcn; embedded `dist`
- [0009](docs/architecture/decisions/0009-redis-pubsub-for-sse-fanout.md) Redis pub/sub fan-out for `EventChannel<T>` SSE
- [0010](docs/architecture/decisions/0010-test-project-structure.md) Test project structure
- [0011](docs/architecture/decisions/0011-docker-images-and-semver-pipeline.md) Docker images and semver pipeline
- [0012](docs/architecture/decisions/0012-transactional-dossier-publication.md) Dossier submission, durable Kafka publication and retry
- [0013](docs/architecture/decisions/0013-gebruikers-rollen-en-profielen.md) Gebruikers, rollen, `user-rollen`, profielen, Regiseur, invite flow, cutover
- [0014](docs/architecture/decisions/0014-admin-portal-in-security.md) Admin portal for user management, hosted by Security
- [0015](docs/architecture/decisions/0015-kubernetes-status-page.md) Kubernetes service availability and uptime history

# Flowchart maintenance

Each service keeps its own `FlowChart.md` in its project root
(`src/<Project>/FlowChart.md`). Keep it current when changing HTTP routes,
Kafka topics, consumers, projectors or their data flows. Show only registered
behavior as active and note gaps separately. Full rules and Mermaid conventions:
[docs/architecture/flowchart-maintenance.md](docs/architecture/flowchart-maintenance.md).

# Working rules

Full version: [docs/architecture/engineering-rules.md](docs/architecture/engineering-rules.md).

- Inspect existing code, `Directory.*`, `global.json`, tests and the relevant
  ADR/skill before changing anything; verify names and commands, don't infer them.
- Preserve architecture and public behavior. Extend established patterns; if none
  fits, propose options and trade-offs first. Record decisions as ADRs.
- Treat event schemas, API contracts, persisted data and security boundaries as
  compatibility-sensitive. Don't change schema or upgrade packages unprompted.
- Messaging: consider idempotency, retries, duplicates, ordering, poison messages
  and cancellation; never claim exactly-once.
- Aspire: keep the resource model; no hard-coded addresses or credentials.
- Tests: TUnit; never weaken, skip or delete tests to get green; report exactly
  which commands ran.
- Never commit secrets or log sensitive data; keep auth and data isolation intact.
- Make the smallest coherent change, review the diff, state what was not verified.

## Agent skills

### Issue tracker

Issues and specs live in GitHub Issues for `pmdevers/AsyncHypotheek`; use the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

Use `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, and `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

This is a single-context repository. Read `GLOSSARY.md` and relevant ADRs in `docs/adr/` before domain or architecture work. See `docs/agents/domain.md`.

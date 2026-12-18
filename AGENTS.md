# Flowchart maintenance

Keep [docs/FlowChart.md](docs/FlowChart.md) current when changing HTTP routes,
Kafka topics or consumers, projectors, or their relevant data flows.

## What to include

- Trace registrations from `Program.cs` through
  `src/AsyncHypotheek/Configuration/MiddlewareConfig.cs` and the feature
  `Feature.cs` files. Include all mapped HTTP routes, health checks, UI/static
  handling, and environment-specific routes. Resolve route-group prefixes,
  route constants, HTTP methods, and constraints from the source.
- Include every registered Kafka topic consumer and projector. Trace producer
  calls, topic configuration, state and error outputs, stores, channels, and
  SSE endpoints to show their actual connections.
- Show only registered behavior as active. Note relevant unmapped features,
  missing consumers, and incomplete or failing paths separately; do not imply
  that a topic or repository has a working consumer or storage path without
  verifying it. Remove or update these notes when the code changes.
- Preserve the distinction between an accepted request and asynchronous
  processing, and mention environment-dependent behavior where applicable.

## Mermaid conventions

Maintain a left-to-right `flowchart LR` in `docs/FlowChart.md`, with subgraphs
for related features and labeled arrows where they clarify events or filtering.
Use:

- Rectangles (`id["label"]`) for endpoints, handlers, consumers, projectors,
  channels, stores, and the HTTP client. Include HTTP methods and full routes
  on endpoint labels; identify SSE endpoints.
- Horizontal cylinders for Kafka topics, using Mermaid 11.3+ syntax:
  `id@{ shape: h-cyl, label: "topic-name" }`.
- A vertical cylinder (`id[("label")]`) for the database, not for Kafka topics.
- Directed arrows for message and request flows, and bidirectional arrows for
  stores that are both read and written. Show only connections supported by
  the code.

After editing, check the diagram against the current registrations and handlers,
and render the Mermaid block when a compatible renderer is available. Keep the
explanatory notes aligned with the diagram and code.



# AI-assisted engineering rules

The following rules extend the existing repository instructions. The original flowchart-maintenance requirements above remain in force.


## Mission

Make safe, incremental changes to AsyncHypotheek while preserving its established architecture, domain behavior, and engineering conventions. Prefer extending a proven repository pattern over introducing a new abstraction.

## Instruction precedence

1. System, platform, and tool safety requirements.
2. Existing repository policies and the root `AGENTS.md`.
3. Applicable directory-scoped instructions.
4. Relevant `.agents/skills/*/SKILL.md` guidance.
5. The task request.

If instructions conflict, do not silently choose a behavior that risks data loss, security, compatibility, or architectural drift. Explain the conflict and ask when it materially affects the result.

## Repository discovery — mandatory before implementation

Before changing code:

1. Read the existing root `AGENTS.md` and any nearer instruction files.
2. Inspect the solution, project files, `Directory.*` build configuration, `global.json`, package management, CI workflows, and relevant tests.
3. Trace the existing implementation of the feature or pattern being changed.
4. Read the applicable skills; treat their repository-specific examples as authoritative only when their referenced files still exist and match current code.
5. Identify affected projects, runtime services, message contracts, persistence, and deployment configuration.

Do not infer project names, namespaces, commands, package versions, or architectural boundaries from this document. Verify them in the repository.

## Architecture preservation

- Preserve the current architecture and public behavior unless the task explicitly authorizes a change.
- Follow existing feature registration, endpoint, domain, persistence, messaging, projection, and real-time communication patterns.
- Do not introduce a second abstraction for a capability already provided by an established project/library.
- Keep dependency direction consistent with the existing project graph.
- Avoid coupling domain logic to hosting, transport, persistence, or framework details unless the existing design explicitly requires it.
- Treat event schemas, API contracts, persisted data, and security boundaries as compatibility-sensitive.
- If no established pattern fits, present the proposed pattern, alternatives, trade-offs, and migration impact before introducing it.
- Record material architectural decisions in the repository's existing ADR/documentation convention. Do not invent a competing convention.

## .NET and C#

- Follow the SDK, target frameworks, language version, analyzers, nullable settings, formatting, and package-management policy already configured by the repository.
- Prefer clear, idiomatic, asynchronous C#; propagate cancellation tokens through asynchronous call chains where supported.
- Use dependency injection and options/configuration conventions already established by the solution.
- Avoid unnecessary abstractions, service-locator patterns, hidden global state, and speculative generalization.
- Do not upgrade frameworks or packages unless requested or necessary for the task; explain any required upgrade.

## .NET Aspire

- Preserve the existing AppHost resource model and service topology.
- Use existing Aspire service discovery, resource references, health checks, and configuration conventions.
- Do not hard-code service addresses, credentials, or environment-specific endpoints.
- Keep local orchestration concerns separate from application business logic.
- Verify actual Aspire CLI commands and project paths before documenting or executing them.

## Messaging and asynchronous workflows

- Preserve existing message contracts and delivery semantics.
- Consider idempotency, retries, duplicate delivery, ordering, poison messages, cancellation, and observability when changing consumers or producers.
- Do not claim exactly-once processing unless the complete end-to-end design proves it.
- Treat event versioning and backward compatibility as explicit concerns.
- Avoid blocking work in message handlers and real-time delivery paths.

## Persistence and read models

- Follow the existing persistence and projection model.
- Consider transaction boundaries, concurrency, retries, migration safety, and consistency delays.
- Do not change schema or migration behavior without explaining deployment and rollback implications.
- Make cache invalidation and read-model freshness explicit when relevant.

## Testing

- Use TUnit for new tests and when materially extending tests, consistent with the user's selected convention.
- First inspect existing test projects, fixtures, conventions, and CI invocation. Do not convert existing test frameworks wholesale as incidental cleanup.
- Add tests at the narrowest meaningful level and add integration/contract tests where boundaries or infrastructure behavior are involved.
- Tests must assert externally meaningful behavior, not merely mirror implementation details.
- Never weaken, delete, skip, or make tests conditional merely to obtain a passing build without explicit justification.
- Report exactly which commands ran and whether they passed. Never claim tests passed if they were not run.

## Security and privacy

- Never commit secrets, tokens, credentials, private customer data, or production data.
- Preserve authentication, authorization, tenant/data isolation, and audit boundaries.
- Validate untrusted input at trust boundaries.
- Do not log secrets, tokens, sensitive payloads, or personal data.
- Treat changes to identity, authorization, encryption, or sensitive data access as security-sensitive and request review where appropriate.

## Change workflow

1. Restate the intended outcome and identify constraints.
2. Inspect the smallest relevant part of the solution.
3. State a concise plan for non-trivial work.
4. Implement the smallest coherent change.
5. Run relevant formatting, build, and tests using verified repository commands.
6. Review the diff for unintended changes, compatibility, security, and documentation.
7. Report changed files, behavior, validation performed, remaining risks, and anything not verified.

## Completion standard

A task is complete only when the requested change is implemented, relevant checks are reported truthfully, documentation is updated where needed, and unresolved risks or assumptions are visible.

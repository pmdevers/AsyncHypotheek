# Flowchart maintenance

Each service keeps its own `FlowChart.md` in its project root
(`src/<Project>/FlowChart.md`) and keeps it current when changing HTTP routes,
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

A topic shared with another service appears in each service's chart as a Kafka
topic; note the producing or consuming service in the notes. Do not draw
service-to-service HTTP arrows (ADR 0001).

Maintain a left-to-right `flowchart LR` in the service's `FlowChart.md`, with subgraphs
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

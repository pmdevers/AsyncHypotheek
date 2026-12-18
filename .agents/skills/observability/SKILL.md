---
name: observability
description: Logging, metrics, and distributed tracing for the AsyncHypotheek repository. Read when changing or reviewing this area.
---

# Observability

## Purpose
Keep diagnostics coherent across AsyncHypotheek services and asynchronous workflows.

## Mandatory discovery
Inspect service defaults, OpenTelemetry setup, logging providers, activity propagation, metrics conventions, health checks, and dashboard configuration.

## Rules
- Reuse the configured OpenTelemetry and logging pipeline.
- Preserve trace context across supported HTTP and messaging boundaries.
- Prefer structured logs and low-cardinality metric dimensions.
- Never use customer identifiers, email addresses, tokens, or arbitrary payload values as metric labels.
- Avoid logging secrets and sensitive payloads.
- Add meaningful spans/metrics around important boundaries, not every trivial method.
- Keep health/readiness semantics aligned with actual service dependencies.

## Validation
Check that telemetry remains connected across the affected service boundary and that tests do not depend on a specific exporter unless intended.

## Canonical examples (inspected on 2026-12-18; `main` at `45d035501b2d4c0cc23946c3d4f4372b0cb5e97e`)
- `src/AsyncHypotheek.ServiceDefaults/Extensions.cs` — logging, OpenTelemetry metrics/tracing, OTLP exporter activation, service discovery, and health checks.
- `src/AsyncHypotheek/Configuration/MiddlewareConfig.cs` — `/ready`, `/startup`, `/liveness`, and default health endpoints.
- `src/AsyncHypotheek/Configuration/ServicesConfig.cs` — application health checks and MinimalKafka dashboard registration.
- `src/AsyncHypotheek.AppHost/AppHost.cs` — local infrastructure resources and startup dependencies.

The inspected setup instruments ASP.NET Core, HttpClient, and runtime metrics. Do not assume Kafka spans/metrics or cross-process trace propagation are configured without further evidence.
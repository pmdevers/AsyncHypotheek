---
name: aspire-topology
description: Aspire AppHost topology and service configuration for the AsyncHypotheek repository. Read when changing or reviewing this area.
---

# Aspire Topology

## Purpose
Extend the current .NET Aspire orchestration model safely.

## Mandatory discovery
Inspect AppHost project(s), Aspire package versions, resource graph, service defaults, environment configuration, secrets, health checks, and run scripts.

## Procedure
1. Identify the resource and dependent services.
2. Follow the current resource declaration and reference pattern.
3. Keep secrets in the established secret/configuration provider.
4. Use service discovery and generated connection configuration where already established.
5. Consider readiness, health, startup ordering, persistence, and local developer experience.
6. Update topology documentation and tests if behavior changes.

## Do not
- Hard-code machine-specific addresses or credentials.
- Put application business logic in AppHost.
- assume a particular Aspire API without checking the pinned package version.
- Change topology without identifying dependent projects.

## Validation
Use the actual solution's documented Aspire commands and verify the affected resources.

## Canonical examples (inspected on 2026-12-18; `main` at `45d035501b2d4c0cc23946c3d4f4372b0cb5e97e`)
- `src/AsyncHypotheek.AppHost/AppHost.cs` — PostgreSQL databases, Redis, Redpanda, topic initialization, and project references.
- `src/AsyncHypotheek.AppHost/AsyncHypotheek.AppHost.csproj` — AppHost SDK and Aspire resource packages.
- `src/AsyncHypotheek.ServiceDefaults/Extensions.cs` — service discovery, HTTP resilience, health checks, and OpenTelemetry defaults.
- `Directory.Packages.props` — centrally managed Aspire package versions.

Note: the AppHost project uses `Microsoft.NET.Sdk` with explicit `Aspire.Hosting.*` package references (17.0.2) and registers services with `AddDotnetProject(name, path)` instead of `ProjectReference` + `AddProject<T>`. No CI workflow or documented Aspire run command was found in the inspected tree.
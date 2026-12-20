# ADR 0007: Technology stack and build hygiene

- Status: Accepted
- Date: 2026-12-20

## Decision
.NET 10, C# 14, nullable enabled; central package management
(`Directory.Packages.props`) with lock files; Aspire for orchestration;
MinimalKafka on Redpanda; EF Core with Npgsql; Redis; OpenTelemetry; Serilog;
TUnit. Sonar, Serilog and MessagePack analyzers and NuGet audit are enabled via
`Directory.Build.props` / `Directory.Packages.props`.

## Consequences
Do not upgrade frameworks or packages as incidental cleanup.

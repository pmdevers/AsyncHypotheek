---
name: tunit-testing
description: TUnit test conventions for the AsyncHypotheek repository. Read when changing or reviewing this area.
---

# TUnit Testing

## Purpose
Use TUnit for new and extended tests in AsyncHypotheek, as selected for this agent system.

## Mandatory discovery
Verify the installed TUnit package versions, test SDK/runner, target framework, fixtures, parallelization defaults, data-driven test conventions, and CI invocation. Do not assume that `dotnet test` is the correct runner command for this repository.

## Test design
- Prefer behavior-focused, deterministic tests.
- Name tests for scenario and expected outcome using the repository's naming convention.
- Use existing fixtures and builders.
- Keep test data isolated and avoid shared mutable state.
- Test cancellation, validation, authorization, duplicates, and failure paths where relevant.
- Use integration tests for real infrastructure boundaries when practical.
- Use bounded eventual-condition polling rather than arbitrary sleeps for asynchronous workflows.

## Migration policy
Do not migrate existing xUnit/NUnit/MSTest projects wholesale as part of unrelated work. If migration is explicitly requested, propose a staged plan and validate CI/tooling first.

## Completion
Report exact commands, test counts/results when available, and tests not run.

## Current status (inspected on 2026-12-18; `main` at `45d035501b2d4c0cc23946c3d4f4372b0cb5e97e`)
- The solution file `AsyncHypotheek.slnx` contains an empty `/test/` solution folder and no test project entries.
- `Directory.Packages.props` includes `Microsoft.NET.Test.Sdk` `18.8.1` and `coverlet.collector` `10.0.1`, but no TUnit package references were found.
- No `.github/workflows/` CI workflow was present in the inspected tree.

TUnit remains the selected convention for new tests, but it is **not configured or verified yet**. Before adding tests, establish the supported TUnit package/runner integration for the pinned .NET 10 SDK and CI environment. Do not claim `dotnet test` or any other runner command works until verified. A separate setup change should add a minimal test project, a representative test, and CI execution before broad test authoring.

## Current status (inspected on 2026-12-18; `main` at `45d035501b2d4c0cc23946c3d4f4372b0cb5e97e`)
- The solution file `AsyncHypotheek.slnx` contains an empty `/test/` solution folder and no test project entries.
- `Directory.Packages.props` includes `Microsoft.NET.Test.Sdk` `18.8.1` and `coverlet.collector` `10.0.1`, but no TUnit package references were found.
- No `.github/workflows/` CI workflow was present in the inspected tree.

TUnit remains the selected convention for new tests, but it is **not configured or verified yet**. Before adding tests, establish the supported TUnit package/runner integration for the pinned .NET 10 SDK and CI environment. Do not claim `dotnet test` or any other runner command works until verified. A separate setup change should add a minimal test project, a representative test, and CI execution before broad test authoring.
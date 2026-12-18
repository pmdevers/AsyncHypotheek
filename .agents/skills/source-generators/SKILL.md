---
name: source-generators
description: Roslyn source generator conventions for the AsyncHypotheek repository. Read when changing or reviewing this area.
---

# Source Generators

## Purpose
Maintain source generators and their consumers with deterministic output and useful diagnostics.

## Mandatory discovery
Inspect generator projects, Roslyn package versions, incremental pipeline design, analyzer config inputs, diagnostics, snapshots/golden tests, and consumer projects.

## Rules
- Follow the existing incremental generator pattern where applicable.
- Keep generation deterministic and independent of machine state.
- Validate malformed and partial inputs without crashing the compiler.
- Emit stable, actionable diagnostics with correct source locations.
- Avoid unnecessary allocations and repeated semantic-model work.
- Test generated output, diagnostics, and edge cases using existing test infrastructure.
- Preserve generated API compatibility for consumers.

## Do not
- Change generated output format casually.
- Depend on runtime services or network access during compilation.
- Edit generated artifacts manually unless the repository explicitly requires checked-in generated files.

## Canonical examples (inspected on 2026-12-18; `main` at `45d035501b2d4c0cc23946c3d4f4372b0cb5e97e`)
- `src/AsyncHypotheek.Generators/ValueObjectIdGenerator.cs` — incremental generator pipeline and diagnostics `AHGEN001` / `AHGEN002`.
- `src/AsyncHypotheek.Generators/TemplateHelper.cs` and `src/AsyncHypotheek.Generators/Templates/` — embedded generation templates.
- `src/AsyncHypotheek.Generators/AsyncHypotheek.Generators.csproj` — Roslyn package and analyzer project settings.
- `src/AsyncHypotheek.Shared/Domain/ValueObjects/` — shared value objects that consume generated ID support.
- `src/AsyncHypotheek/AsyncHypotheek.csproj` and `src/AsyncHypotheek.Security/AsyncHypotheek.Security.csproj` — analyzer project references.

No generator test project or snapshot tests were present in the inspected solution tree. Add tests for generated source, diagnostics, and invalid declarations when the test infrastructure is introduced.
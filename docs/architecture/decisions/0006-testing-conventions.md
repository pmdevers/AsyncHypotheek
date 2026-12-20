# ADR 0006: Testing conventions

- Status: Accepted
- Date: 2026-12-20

## Decision
- TUnit on Microsoft.Testing.Platform; `global.json` opts `dotnet test` in:
  `dotnet test test/AsyncHypotheek.FinancielePositie.Tests`.
- Handlers are tested directly as static methods.
- Hand-written fakes (e.g. `RecordingProducer`) are used; no mocking library.
- Tests assert externally meaningful behavior and are never weakened or skipped
  just to pass.

## Consequences
Add integration/contract tests where infrastructure boundaries are involved.

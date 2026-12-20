# ADR 0010: Test project structure

- Status: Accepted
- Date: 2026-12-20

## Context
Test projects live in `test/` but have grown ad hoc: some are flat, and shared
fakes are not clearly placed. [ADR 0006](0006-testing-conventions.md) defines
how tests are written; this ADR defines how test projects are organised.

## Decision
- One test project per production project, named `<Project>.Tests`
  (e.g. `src/AsyncHypotheek.Security` -> `test/AsyncHypotheek.Security.Tests`).
  Do not create cross-service test projects; services must not depend on each
  other (see [ADR 0001](0001-no-http-between-services.md)).
- Test projects reference only the project under test (plus `Shared` when the
  production project does) and use TUnit on Microsoft.Testing.Platform.
- The folder layout mirrors the production project, so tests sit where the
  code lives: `Features/<Feature>/...` for slices, `Domain/...` for domain
  types, `Infrastructure/...` for persistence/messaging. Do not use a flat
  root once a project has more than a few files.
- One test class per subject under test, named `<Subject>Tests`
  (`CreateLeningdeelTests`, `LeningdeelProjectorTests`), in a file with the
  same name. Namespaces follow the folder structure.
- Inside a test class, group related tests in public nested classes named
  after the member or scenario under test (`EmailTests.TryParse`,
  `EmailTests.Create`). Test methods then state only the behavior
  (`RejectsInvalidValue`) and no longer repeat the subject or member name.
  A class with a single group of tests may stay flat.
- Test method names describe behavior in the domain language of
  [ADR 0005](0005-dutch-domain-language.md) where the subject is a domain
  concept; the subject type keeps its production name.
- Hand-written fakes and test data builders live in a `Support/` folder of the
  test project that uses them. Promote to a shared test-support project only
  when two or more test projects need the same fake, and then keep it
  dependency-light (no references to service projects).
- Test kinds are separated by folder, not by project, until infrastructure is
  required: unit tests are the default; tests needing real Postgres/Redpanda
  go in an `Integration/` folder (or a dedicated `<Project>.IntegrationTests`
  project once they need container orchestration) and must not run in the
  default unit-test path unnecessarily.
- Distributed-application (Aspire) tests belong in a dedicated
  `AsyncHypotheek.Tests`-style project that references `AppHost`, not in
  service test projects.
- Every test project is part of `AsyncHypotheek.slnx` and runnable with
  `dotnet test test/<Project>.Tests`.

## Consequences
- Locating tests for a file is predictable; new slices add a matching folder.
- Existing flat projects are reorganised opportunistically when touched, not
  in a bulk move.
- Shared fakes stay local until duplication proves a shared project is needed.

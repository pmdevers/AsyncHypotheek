# ADR 0003: Vertical feature slices and service layout

- Status: Accepted
- Date: 2026-12-20

## Context
Services need a uniform, discoverable structure so features are added the same
way everywhere.

## Decision
- Each service has `Configuration/`, `Domain/`, `Features/` and `Infrastructure/`.
- `Program.cs` chains `AddServiceDefaults().AddLoggerConfigs()
  .AddInfrastructure().AddServiceConfigs()`, then `UseAppMiddleware()` and
  `MapDefaultEndpoints()`.
- `Features/<Aggregate>/` holds one static class per operation (`CreateX`,
  `GetX`) with `const string Route` and `static HandleAsync` (using
  `[FromBody]`/`[FromServices]` and a `CancellationToken`), plus `Realtime`,
  `XProjector` and a `Feature.cs` exposing `MapX()` on `WebApplication`.
- Routes use `app.MapGroup("/api/<plural>").WithTags("<Plural>")`.
- Portals behind the shared host (Klant, Acceptant) prefix their routes with
  the portal path (`/klant/api/users`, `/acceptant/api/users`, `/klant/antiforgery`),
  so the gateway/HTTPRoute can route purely on path prefix (`deploy/production/httproute.yaml`).
- New features and domain projects follow the `add-feature` and
  `add-domain-project` skills.

## Consequences
- Handlers are plain static methods that can be unit-tested directly.
- Do not introduce a parallel registration mechanism.

Reference: `src/AsyncHypotheek.FinancielePositie`, `src/AsyncHypotheek`.

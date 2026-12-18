---
name: feature-registration
description: Feature registration and endpoint composition for the AsyncHypotheek repository. Read when changing or reviewing this area.
---

# Feature Registration

## Purpose
Help agents extend the application's existing feature registration and HTTP endpoint composition model without inventing parallel registration mechanisms.

## Mandatory discovery
- Locate at least two existing feature implementations.
- Find the actual `Feature.cs` or equivalent registration entry points, endpoint mapping conventions, DI registration, and any feature discovery mechanism.
- Confirm naming, namespace, assembly scanning, and ordering rules from code.
- Record canonical file paths in this skill after verification.

## Procedure
1. Identify the feature boundary and its existing registration lifecycle.
2. Follow the closest matching feature's folder, naming, and dependency pattern.
3. Keep endpoint mapping, application behavior, and infrastructure composition in the same separation used by neighboring features.
4. Register dependencies using the existing composition root.
5. Add tests for route behavior, validation, authorization, and error responses as applicable.
6. Update API/feature documentation if the externally visible behavior changes.

## Do not
- Invent a new mediator, handler, or endpoint abstraction.
- Add global registration magic when explicit registration is the established pattern.
- Duplicate shared route or validation conventions.

## Validation
Verify endpoint registration, DI resolution, route behavior, and tests using repository commands.

## Canonical examples (inspected on 2026-12-18; `main` at `45d035501b2d4c0cc23946c3d4f4372b0cb5e97e`)
- `src/AsyncHypotheek/Configuration/MiddlewareConfig.cs` — explicit application-level feature registration.
- `src/AsyncHypotheek/Features/Dossiers/Feature.cs` — grouped HTTP routes, Kafka topic, projector, and endpoint mapping.
- `src/AsyncHypotheek/Features/Documents/Feature.cs` — feature mapping plus environment-specific antiforgery behavior.
- `src/AsyncHypotheek/Features/Medewerkers/Feature.cs` and `src/AsyncHypotheek/Features/Hypotheekgevers/Feature.cs` — further feature examples.
- `src/AsyncHypotheek/Program.cs` — application composition root.

Registration is explicit; do not assume assembly scanning or automatic feature discovery. Route prefixes and methods must be resolved from each feature and its route constants.
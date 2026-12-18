---
name: security-boundaries
description: Security and identity boundaries for the AsyncHypotheek repository. Read when changing or reviewing this area.
---

# Security Boundaries

## Purpose
Preserve authentication, authorization, and data isolation across application and portal boundaries.

## Mandatory discovery
Trace authentication configuration, identity provider integration, claims mapping, authorization policies, endpoint enforcement, service-to-service trust, tenant/user scoping, and security tests.

## Checklist
- Authentication is not confused with authorization.
- Every protected endpoint enforces the intended policy.
- Data access is scoped to the authorized subject/tenant.
- Trust boundaries are explicit between portals and backend services.
- Tokens, secrets, and personal data are not logged.
- Cookie, token, CORS, CSRF, and redirect settings follow current application design.
- Error responses do not disclose sensitive internals.

## Rules
- Do not weaken existing policies to make a workflow work.
- Do not trust client-supplied identity or tenant identifiers without server-side validation.
- Treat changes to identity flows and sensitive data access as security-sensitive.
- Add negative tests for unauthorized and cross-scope access.

## Canonical examples (inspected on 2026-12-18; `main` at `45d035501b2d4c0cc23946c3d4f4372b0cb5e97e`)
- `src/AsyncHypotheek.Security/` — separate security service and database boundary.
- `src/AsyncHypotheek.Security/Features/Users/UserProjector.cs` — user state projection.
- `src/AsyncHypotheek.Security/Infrastructure/Storage/AppDbContext.cs` — security persistence model.
- `src/AsyncHypotheek.AppHost/AppHost.cs` — separate `securitydb` and Security project resource wiring.
- `src/AsyncHypotheek/Features/Documents/Feature.cs` — environment-specific antiforgery behavior for document upload.

Important limitation: the inspected files establish a separate Security service/database and antiforgery handling, but do not establish a complete authentication/authorization policy model. Trace the full identity and access-control path before claiming endpoints are protected or changing trust boundaries.
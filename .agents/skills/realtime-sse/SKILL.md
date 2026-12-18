---
name: realtime-sse
description: Server-Sent Events and real-time delivery for the AsyncHypotheek repository. Read when changing or reviewing this area.
---

# Real-time SSE

## Purpose
Maintain the application's existing server-sent event patterns, including channel lifecycle and client-visible event contracts.

## Mandatory discovery
Inspect current SSE endpoints, event channel abstractions, subscription lifecycle, serialization, authorization, cancellation, and browser/client reconnection behavior.

## Checklist
- Authentication and authorization for subscriptions.
- Tenant/user scoping and data isolation.
- Subscription disposal on disconnect/cancellation.
- Bounded buffering and slow-client behavior.
- Heartbeats, reconnect behavior, and event identifiers if implemented.
- Ordering and duplicate semantics.
- Backpressure and resource cleanup.
- Avoiding sensitive data in event payloads and logs.

## Implementation
Follow existing channel and endpoint conventions. Keep event contracts stable and test connection, delivery, cancellation/disconnect, authorization, and failure behavior.

## Do not
- Create unbounded per-client queues without an explicit capacity strategy.
- Treat SSE as a durable message transport.
- Leak events across users, tenants, or authorization scopes.

## Canonical examples (inspected on 2026-12-18; `main` at `45d035501b2d4c0cc23946c3d4f4372b0cb5e97e`)
- `src/AsyncHypotheek.Shared/Features/Channels/EventChannel.cs` and `EventChannelExtensions.cs` — shared channel implementation and registration.
- `src/AsyncHypotheek/Features/Dossiers/Realtime.cs` — dossier stream consumer and dossier-ID filtering.
- `src/AsyncHypotheek/Features/Documents/Realtime.cs` — document SSE endpoint.
- `src/AsyncHypotheek/Features/Dossiers/Feature.cs` and `src/AsyncHypotheek/Features/Documents/Feature.cs` — realtime route and topic registration.
- `src/AsyncHypotheek.Klant/Features/Users/` — portal-side user read-model and realtime handling; inspect individual files before extending.
- `docs/Streaming.md` — documented user-stream sequence.

Verify channel capacity, backpressure, reconnect semantics, and authorization per endpoint; the presence of `Results.ServerSentEvents` alone does not establish these properties. No SSE tests were present in the inspected tree.
# ADR 0015: Kubernetes status page

- Status: Accepted
- Date: 2026-12-24

## Context

Users need one page with current availability and recent history for the six
production AsyncHypotheek services, even when the application gateway routes
for the portals are unhealthy.

## Decision

Run Gatus as a separate Kubernetes workload at `https://hypotheken.patrick-evers.nl`.
It polls each service's existing `/ready` endpoint every minute via Kubernetes
Service DNS. These are monitoring probes, not service-to-service business
traffic. The status page does not use Kubernetes API credentials. Public
results hide probe URLs, hostnames, conditions, and errors.

Keep sample history in SQLite on a dedicated persistent volume. Run one
replica with a `Recreate` deployment strategy so two processes do not share
the database during a rollout.

## Consequences

The page measures in-cluster service readiness, not individual pod health,
public ingress reachability, or complete business workflows. It requires a
default Kubernetes StorageClass and an HTTPS Gateway listener that admits
the hostname and serves a matching certificate.

# AsyncHypotheek.Developer

Development-only workflow API and portal backend. The service owns the
`AsyncHypotheekDeveloper` database, only observes the `user-events` and
`user-errors` topics, and exposes the read, reconcile, cleanup and SSE routes
under `/api/developer`. It has no start action anymore (ADR 0013 step 3).

The service is effectively obsolete: Adviseurs are created through the Security
seed (`docs/development/adviseur-login.md`) and the `/beheer` admin portal. It
is a candidate for deletion in a later change.

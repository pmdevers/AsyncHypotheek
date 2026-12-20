# AsyncHypotheek Pattern Catalog

Source inspection baseline: `main` at `45d035501b2d4c0cc23946c3d4f4372b0cb5e97e` (2026-12-18). “Source inspected” means representative implementation files were read; it does not mean behavior has been integration-tested.

| Pattern | Skill | Status | Canonical source | Tests / gaps |
|---|---|---|---|---|
| Explicit feature registration and endpoint composition | `feature-registration` | Source inspected | `src/AsyncHypotheek/Configuration/MiddlewareConfig.cs`; `src/AsyncHypotheek/Features/Dossiers/Feature.cs`; `src/AsyncHypotheek/Features/Documents/Feature.cs` | No test projects in solution tree |
| MinimalKafka producer, consumer, projector registration | `minimal-kafka` | Source inspected | `src/AsyncHypotheek/Configuration/ServicesConfig.cs`; `src/AsyncHypotheek/Features/Dossiers/CreateDossier.cs`; `src/AsyncHypotheek/Features/Dossiers/Feature.cs` | Package `0.19.0-alpha002`; delivery/retry semantics need validation |
| Aggregate projection and offset-aware EF store | `event-projectors` | Source inspected | `src/AsyncHypotheek/Features/Dossiers/DossierProjector.cs`; `src/AsyncHypotheek/Infrastructure/Kafka/AggregateStore.cs` | No projector/store tests found |
| SSE and event-channel delivery | `realtime-sse` | Source inspected | `src/AsyncHypotheek/Features/Dossiers/Realtime.cs`; `src/AsyncHypotheek/Shared/Features/Channels/EventChannel.cs` | Backpressure, auth, reconnect and cancellation behavior need tests |
| Aspire resource topology | `aspire-topology` | Source inspected | `src/AsyncHypotheek.AppHost/AppHost.cs`; `src/AsyncHypotheek.ServiceDefaults/Extensions.cs` | SDK/package version alignment needs verification |
| TUnit testing | `tunit-testing` | Configured | `Directory.Packages.props`; `test/AsyncHypotheek.FinancieringsOpzet.Tests/` | No CI workflow or PostgreSQL/Kafka integration tests found |
| EF Core aggregate persistence and Redis read models | `persistence-readmodels` | Source inspected | `src/AsyncHypotheek/Infrastructure/Storage/AppDbContext.cs`; `src/AsyncHypotheek.Klant/Infrastructure/Storage/RedisUnitOfWork.cs` | No persistence integration tests found |
| Roslyn incremental source generator | `source-generators` | Source inspected | `src/AsyncHypotheek.Generators/ValueObjectIdGenerator.cs`; `src/AsyncHypotheek.Generators/TemplateHelper.cs` | No generator test/snapshot project found |
| Security service and identity boundary | `security-boundaries` | Partial source inspection | `src/AsyncHypotheek.Security/`; `src/AsyncHypotheek.AppHost/AppHost.cs` | Full authentication/authorization policy flow not established |
| OpenTelemetry and health checks | `observability` | Source inspected | `src/AsyncHypotheek.ServiceDefaults/Extensions.cs`; `src/AsyncHypotheek/Configuration/MiddlewareConfig.cs` | Kafka instrumentation/trace propagation not established |

## Verification record

- Inspected branch: `main`.
- Inspected commit: `45d035501b2d4c0cc23946c3d4f4372b0cb5e97e`.
- Framework: `net10.0`; C# `14.0` from `Directory.Build.props`.
- Central MinimalKafka version: `0.19.0-alpha002`.
- Test infrastructure: TUnit is configured for `test/AsyncHypotheek.FinancieringsOpzet.Tests`; no CI workflow was found.
- Aspire: AppHost declares SDK `13.4.3`; central package file lists Hosting packages `13.6.5`. Confirm effective version alignment before changing it.

Update this record when the canonical source, package versions, test infrastructure, or runtime behavior changes. Do not mark an untested behavior as verified merely because its source path is known.

# Data.Actors

`EntityDataGrain` persists one record through `RecordGrainStorage`, a custom grain storage over `IRecordRepository`. It sets the first `eTag` and the timestamps. The storage reads nothing, so a taken id is refused by the unique `_id`, and the activation is dropped after each write. The grains do not resolve tenants: the database prefix resolver picks the tenant's database. `EntityRecordsGrain` is a stateless reader that has the repository injected. Registered by `AddDataActors`. Has no project reference to `Data.Core`: `IRecordRepository` from `Core.Abstractions` reaches it through `Data.Store`.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
# Data.Actors

`EntityDataGrain` persists one record through `RecordGrainStorage`, a custom grain storage over `IRecordRepository`. It sets the first `eTag` and the timestamps, and answers that the record exists both from its state and from a duplicate key. `EntityRecordsGrain` is a stateless reader. Both refuse a tenant that does not match the key, before touching MongoDB. Registered by `AddDataActors`. Has no project reference to `Data.Core`: `IRecordRepository` from `Core.Abstractions` reaches it through `Data.Store`.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
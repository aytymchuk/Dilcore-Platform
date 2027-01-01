# Data.Actors

`EntityDataGrain` persists and holds one record through `RecordGrainStorage`, a custom grain storage over `IRecordRepository`. It sets the first `eTag` and the timestamps. An update with the held `eTag` merges the changes into the record (objects at any depth, arrays and nulls replace), raises the `eTag` by one and sets `updatedAt`; the storage inserts a record with the first `eTag` and replaces any later one. A delete with the held `eTag` clears the state, which deletes the record, and always drops the activation. The key does not name the entity, so the read made on activation finds nothing: the first get names it, reads the record into state, and later gets are answered from state for that entity only. A taken id is refused by the repository. The activation is dropped after a refused or failed write, after a delete and after a missing record. The grains do not resolve tenants: the database prefix resolver picks the tenant's database. `EntityRecordsGrain` is a stateless reader that has the repository injected. Registered by `AddDataActors`. Has no project reference to `Data.Core`: `IRecordRepository` from `Core.Abstractions` reaches it through `Data.Store`.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
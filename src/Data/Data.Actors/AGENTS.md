# Data.Actors

`EntityDataGrain` persists and holds one record through `RecordGrainStorage`, a custom grain storage over `IRecordRepository`. It sets the timestamps and the `eTag`, which is the time of the write in Unix milliseconds, so that a record made again under the id of a deleted one does not answer to its `eTag`. An update with the held `eTag` merges the changes into the record (objects at any depth, arrays and nulls replace), takes a new `eTag`, always greater than the last, and sets `updatedAt`; the storage inserts a record that is not stored yet and replaces a stored one whose `eTag` is unchanged. A delete with the held `eTag` clears the state, which deletes the record, and always drops the activation. A write with links goes to `IRecordLinkRepository`, which saves it and the related records together; if that changed the record itself, the grain reads it again. The key does not name the entity, so the read made on activation finds nothing: the first get names it, reads the record into state, and later gets are answered from state for that entity only. A taken id is refused by the repository. The activation is dropped after a refused or failed write, after a delete and after a missing record. The grains do not resolve tenants: the database prefix resolver picks the tenant's database. `EntityRecordsGrain` is a stateless reader that has the repository injected. Registered by `AddDataActors`. Has no project reference to `Data.Core`: `IRecordRepository` from `Core.Abstractions` reaches it through `Data.Store`.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
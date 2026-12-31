# Data.Actors.Abstractions

`IEntityDataGrain` (one per record, keyed by `RecordGrainKey`) creates a record, and `IEntityRecordsGrain` (keyed by tenant id) says whether an entity has records; Blueprints uses it before deleting an entity definition. Records cross grain calls as JSON strings, with the shape needed to store them.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
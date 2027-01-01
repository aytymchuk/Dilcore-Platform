# Data.Core

Use-case orchestration for the Data module, registered by `AddDataApplication`. `Abstractions` holds `IRecordRepository`, implemented by `Data.Store`. `CreateRecordCommand`, `UpdateRecordCommand`, `DeleteRecordCommand` and `GetRecordQuery` all run through `LoadEntitySchemaBehavior` (asks `IEntitySchemaGrain` in Blueprints.Actors.Abstractions and refuses an unknown entity). The create command then runs `RefuseAbstractEntityBehavior` and `ValidateRecordFieldsBehavior` (validates values against own and inherited fields, returns all errors by path, drops unknown names, and writes numbers, dates and identifiers as Extended JSON), then the handler saves through `IEntityDataGrain` (keyed by the id from the payload, or a new one) and answers the record as stored, like get. `GetRecordHandler` asks `IEntityDataGrain` for the record and answers it as stored, as plain JSON with the system fields: a field with no stored value is left out, a field added later is absent and a removed one is still there. `UpdateRecordCommand` runs `RefuseAbstractEntityBehavior` too and `ValidateRecordChangesBehavior` (requires `eTag` as a string, validates only the values sent with the same field rules, and drops system fields and unknown names); its handler asks `IEntityDataGrain` to apply the changes and answers the record as stored, like get. `DeleteRecordCommand` runs `RefuseAbstractEntityBehavior` too; its handler requires the `eTag`, asks `IEntityDataGrain` to delete the record and answers its id. Records that point to a deleted one are not changed. Delete does not take the model lock either. A query does not refuse an abstract entity: one made abstract after it had records still shows them. Create does not take the model lock: a lock between record creation and entity deletion is not done yet.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
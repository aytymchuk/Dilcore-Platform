# Data.Actors.Abstractions

`IEntityDataGrain` (one per record, keyed by the record id with the tenant system name as the key extension) creates a record and answers with it, gets it for a named entity, changes some of its values if the caller has the current `eTag`, and deletes it for good on the same condition. A create or an update can carry `InboundLinkSet`s, the related records that have to link to the record, and answers the records it changed or a `LinkRefusal`; `ReloadAsync` makes a grain forget a record that another write changed. `IEntityRecordsGrain` (keyed by the entity definition id) says whether an entity has records; Blueprints uses it before deleting an entity definition. A record crosses grain calls as a `JObject`, so every silo and client that loads these contracts needs `AddRecordSerialization`.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
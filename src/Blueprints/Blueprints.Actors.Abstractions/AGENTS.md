# Blueprints.Actors.Abstractions

`IEntityDefinitionGrain`, `IEntityRelationshipGrain` (keyed by tenant id, the way into changes of both sides of a relationship), `IEntityModelLockGrain` (keyed by tenant id, one change to the model at a time), `IEntitySchemaGrain` (keyed by tenant id, reads an entity's resolved own and inherited field schema by schema name for other modules), and grain commands or DTOs for entity-definition lifecycle, schema lookup, and references. `FieldDefinitionMapper` translates between domain and grain field shapes. `IEntityDefinitionGrain` uses a compound key: the entity-definition id plus the immutable tenant id.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
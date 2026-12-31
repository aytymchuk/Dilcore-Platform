# Blueprints.Actors.Abstractions

`IEntityDefinitionGrain`, `IEntityRelationshipGrain` (keyed by tenant id, the sole entry point for cross-entity relationship changes, `CreateEntityAsync`, and `DrainPendingAsync()`), `IEntityModelLockGrain` (keyed by tenant id, one change to the model at a time), `IEntitySchemaGrain` (keyed by tenant id, reads an entity's own and inherited fields and relationships by schema name for other modules), and grain commands or DTOs for entity-definition lifecycle, schema lookup, and references. `IEntityDefinitionGrain` is strictly single-entity (it handles single-entity lifecycle, self-relationships, and idempotent saga steps driven by `EntityRelationshipGrain`: `ApplyAddReferenceAsync`, `ApplyUpdateReferenceAsync`, `ApplyRemoveReferenceAsync`, `RestoreReferenceAsync`, `ApplyCreateEntityAsync`, and `ApplyRollbackCreateAsync`, using `PlannedEntityDefinitionGrainDto` and `EntityDefinitionGrainDto.RetiredReferenceSchemaNames`). `FieldDefinitionMapper` translates between domain and grain field shapes. The entity grain uses a compound key: the entity-definition id plus the immutable tenant id.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
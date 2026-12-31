# Blueprints.Actors.Abstractions

`IEntityDefinitionGrain`, `IEntityRelationshipGrain` (keyed by tenant id, the entry point for cross-entity relationship changes, `CreateEntityAsync`, and `DrainPendingAsync()`), `IEntityModelLockGrain` (keyed by tenant id, one change to the model at a time), and grain commands or DTOs for entity-definition lifecycle and references. `IEntityDefinitionGrain` exposes single-entity idempotent saga step methods (`ApplyAddReferenceAsync`, `ApplyUpdateReferenceAsync`, `ApplyRemoveReferenceAsync`, `RestoreReferenceAsync`, `ApplyCreateEntityAsync`, and `ApplyRollbackCreateAsync`) driven by `EntityRelationshipGrain`, using `PlannedEntityDefinitionGrainDto` and `EntityDefinitionGrainDto.RetiredReferenceSchemaNames`. `FieldDefinitionMapper` translates between domain and grain field shapes. The entity grain uses a compound key: the entity-definition id plus the immutable tenant id.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
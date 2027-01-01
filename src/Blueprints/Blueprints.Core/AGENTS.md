# Blueprints.Core

Blueprints use cases for entity-definition CRUD, listing, and references. Pipeline behaviors enforce unique schema names, valid inheritance, valid references, and field schema names, and add to returned relationships what the related entity holds, and for a related entity in between the entity on its far side (`RelationshipDescriber`). A definition is not deleted while anything depends on it: `BlockedDeletionBehavior` asks every `IEntityDependencySource` (entities based on it, its relationships with other entities, and its stored records, asked through `IEntityRecordsGrain` in Data.Actors.Abstractions) and returns them in one conflict; see [dependencies.md](../../../.rules/dependencies.md). `DescribeInheritanceBehavior` adds to a returned definition (get, update, add and change relationship) its bases, each described as itself, and the entities based on it (`InheritanceReader`). The create and update handlers send the grain the active and retired top-level field names and relationship schema names that bases and derived entities already have (`TakenFieldNamesReader`), and the create, add relationship and edit relationship handlers send the relationship names and field names along the chains of both sides (`ReferenceChainReader`). Commands marked `IEntityModelChange` (create, update, delete, and the relationship changes) run one at a time per workspace: `SerializeModelChangesBehavior` holds the model lock from their first check to their save and calls `IEntityRelationshipGrain.DrainPendingAsync()` under the lock before running the handler. `CreateEntityDefinitionHandler` routes entity creation through `IEntityRelationshipGrain.CreateEntityAsync`. `DescribePagedDerivedBehavior` names the entities based on each listed definition, with one read for each level. `EntityDefinitionGrainAccessor` resolves tenant-scoped grain references and fails when tenant context is missing. `IEntityDefinitionRepository` is the persistence abstraction. Core also uses Identity Actors.Abstractions for caller checks and Data.Actors.Abstractions for the record check.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
- [Core patterns](../../../.rules/core.md)
- [Entity dependencies](../../../.rules/dependencies.md)
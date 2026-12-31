# Blueprints.Store

MongoDB persistence for entity definitions and pending relationship sagas: `EntityDefinitionRepository`, document mapping, `BlueprintsIndexInitializer`, and `PendingRelationshipChangeRepository` (`IPendingRelationshipChangeRepository`). The entity-definition list is ordered by name and paged in the database, and searches the name, description and schema name. Tenant database prefixing comes from `MultiTenant.MongoDb` for entity definitions. Pending cross-entity relationship changes (`PendingRelationshipChangeDocument`, `PendingRelationshipStepDocument`, `PlannedEntitySnapshotDocument`) live in the non-prefixed `BlueprintsSystem` database in the `pending_relationship_changes` collection without soft delete, so reminder recovery can read, update, and delete them without an ambient tenant context. Store implements Core repository abstractions.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
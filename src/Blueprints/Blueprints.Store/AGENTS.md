# Blueprints.Store

MongoDB persistence for entity definitions: `EntityDefinitionRepository`, document mapping, and `BlueprintsIndexInitializer`. The list is ordered by name and paged in the database, and searches the name, description and schema name. Tenant database prefixing comes from `MultiTenant.MongoDb`. Store implements Core repository abstractions. Blueprints data is tenant-scoped.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
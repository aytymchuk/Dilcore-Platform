# Blueprints.Domain

Blueprints domain model: `EntityDefinition`, field definitions, entity references, metadata, `SchemaNameGenerator`, and `EntityDefinitionLimits`. Schema names are generated from display names and then treated as stable storage and API identifiers.

Each side of a relationship is an `EntityReference` that names the other side. Exactly one side stores the link for records; read it through `EntityDefinition.IsLinkOwner`, which also derives it for relationships saved without it.

Implemented domain parts are entity definitions and relationships. Projections, workflows, views, and forms are not in this model yet.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
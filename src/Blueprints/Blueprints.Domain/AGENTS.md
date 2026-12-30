# Blueprints.Domain

Blueprints domain model: `EntityDefinition`, field definitions, entity references, metadata, `SchemaNameGenerator`, and `EntityDefinitionLimits`. Schema names are generated from display names, only when they hold no non-English letters or digits, and then treated as stable storage and API identifiers. `EntityDefinition` keeps the retired ones of removed fields and relationship sides.

Each side of a relationship is an `EntityReference` that names the other side and has its own name and description; `FindCounterpart` is the one rule for matching the two sides. Each side has its own id; read it through `EntityDefinition.IdOf`, which derives a stable one for sides saved without it. Exactly one side stores the link for records; read it through `EntityDefinition.IsLinkOwner`, which also derives it for relationships saved without it.

An entity with exactly two relationships, both belonging to one, is an entity in between; `IsInBetween` derives it, and nothing stores it.

Implemented domain parts are entity definitions and relationships. Projections, workflows, views, and forms are not in this model yet.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
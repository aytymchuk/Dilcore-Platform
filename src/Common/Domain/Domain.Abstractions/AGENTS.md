# Domain.Abstractions

Shared domain primitives, especially `BaseDomain` and its extensions. Module Domain projects inherit this shape so identity, tenancy, and schema aggregates share id, eTag, and timestamps. It also holds `FieldType` and `SystemFieldNames`, shared by Blueprints and Data.

Terms: [../../../../GLOSSARY.md](../../../../GLOSSARY.md)

## Rules

- [Workflow](../../../../.rules/workflow.md)
- [Evaluation](../../../../.rules/evaluation.md)
- [Maintenance](../../../../.rules/maintenance.md)
- [Production](../../../../.rules/production.md)
- [Architecture](../../../../.rules/architecture.md)
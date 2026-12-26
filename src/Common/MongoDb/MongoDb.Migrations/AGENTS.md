# MongoDb.Migrations

Shared MongoDB index helpers. `MongoIndexManagerExtensions.DropIndexesIfExistAsync` drops named legacy indexes and treats a missing index or collection as success.

Module Store initializers use this when replacing older index definitions. There is no dedicated test project; Store and integration tests cover the composed index setup.

Terms: [../../../../GLOSSARY.md](../../../../GLOSSARY.md)

## Rules

- [Workflow](../../../../.rules/workflow.md)
- [Evaluation](../../../../.rules/evaluation.md)
- [Maintenance](../../../../.rules/maintenance.md)
- [Production](../../../../.rules/production.md)
- [Architecture](../../../../.rules/architecture.md)

# Data.Store.Tests

Unit tests for `Data.Store`: database and collection names, registration and the records repository, including the BSON types it stores. `RecordStorageTests` needs Docker: it stores records in a real MongoDB and checks the types and the tenant database. `RecordLinkStorageTests` needs Docker too and runs a replica set: link transactions and indexes.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Testing](../../../.rules/testing.md)
- [Architecture](../../../.rules/architecture.md)
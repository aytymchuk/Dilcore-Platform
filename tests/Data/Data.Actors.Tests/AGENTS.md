# Data.Actors.Tests

Unit tests for `EntityDataGrain` and `EntityRecordsGrain` in an Orleans test cluster with a mocked repository, including how an update merges and checks the `eTag` how a delete does, and how writes with links are passed on and a grain is reloaded.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Testing](../../../.rules/testing.md)
- [Architecture](../../../.rules/architecture.md)
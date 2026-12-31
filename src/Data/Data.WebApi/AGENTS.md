# Data.WebApi

Data HTTP surface under `/data` and module DI via `AddDataModule`. `POST /data/{entitySchemaName}` needs `workspace.data.write`, binds the body as a `JObject` and answers 201 with the record and its `Location`. The API host maps these endpoints and registers Data actors and storage.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
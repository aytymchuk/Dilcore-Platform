# Data.WebApi

Data HTTP surface under `/data` and module DI via `AddDataModule`. `POST /data/{entitySchemaName}` needs `workspace.data.write`, reads the body with Newtonsoft as one `JObject` and answers 201 with the record and its `Location`. `GET /data/{entitySchemaName}/{id}` needs `workspace.data.read` and answers the record; an id that is not a UUID is a 404. `PATCH /data/{entitySchemaName}/{id}` needs `workspace.data.write`, takes the `eTag` and the values to change, and answers 200 with the record, or 409 for an outdated `eTag`. `DELETE /data/{entitySchemaName}/{id}?eTag=` needs `workspace.data.write` and answers 204; a missing `eTag` is a 400 and an outdated one a 409. The API host maps these endpoints and registers Data actors and storage.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
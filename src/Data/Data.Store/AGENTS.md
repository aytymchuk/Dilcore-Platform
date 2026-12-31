# Data.Store

MongoDB persistence for tenant-scoped data records, and the only place that knows how a record becomes BSON. `RecordRepository` inserts a record and checks that one or any exists, using `IBsonJsonConverter` from `Dilcore.MongoDB.NewtonsoftJson` to turn Extended JSON into BSON types. `DataStorageNames` builds database (`<storage-prefix>_data`) and collection (`<schemaName>`) names. `AddDataDatabase` registers the `Data` database with `TenantDatabasePrefixResolver`. The host registers `AddNewtonsoftJsonDocuments`.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
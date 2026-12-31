# Data.Store

MongoDB persistence for tenant-scoped data records. `DataStorageNames` is the single place that builds database (`<storage-prefix>_data`) and collection (`<schemaName>`) names. `RecordRepository` inserts, reads by id and checks for records, and answers an insert with the values as stored. `RecordBsonConverter` is the single place that converts between record JSON and BSON types. `AddDataDatabase` registers the `Data` database with `TenantDatabasePrefixResolver`. Uses `Dilcore.MongoDB` and `Dilcore.MongoDB.NewtonsoftJson`.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
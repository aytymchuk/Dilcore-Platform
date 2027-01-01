# Data.Store

MongoDB persistence for tenant-scoped data records, and the only place that knows how a record becomes BSON. `RecordRepository` inserts a record, replaces one whose `eTag` is the one before the new one (no match is a conflict), finds one by id (`BsonRecordReader` turns the document back into the Extended JSON the insert took) and checks that any exists, using `IBsonJsonConverter` from `Dilcore.MongoDB.NewtonsoftJson` to turn Extended JSON into BSON types. A record is stored flat: `_id`, `eTag`, `createdAt`, `updatedAt` and its fields at the root. The repository stores `id` as `_id` and answers it as `id`. A record id is unique in the tenant: before an insert, the repository claims it in the `_recordIds` collection (`_id` and `entity`) with one upsert, and an id claimed by another entity is a conflict. A claim without a record is left by a failed insert, and the same entity can use it. Records stored before the registry have no claim. Deleting a record must remove its claim. `DataStorageNames` builds database (`<storage-prefix>_data`) and collection (`<schemaName>`) names. `AddDataDatabase` registers the `Data` database with `TenantDatabasePrefixResolver`. The host registers `AddNewtonsoftJsonDocuments`.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
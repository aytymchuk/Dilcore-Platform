# Data.Store

MongoDB persistence for tenant-scoped data records, and the only place that knows how a record becomes BSON. `RecordRepository` inserts a record, replaces one that has a given `eTag` (no match is a conflict), deletes one that has a given `eTag` (no match is a conflict), finds one by id (`BsonRecordReader` turns the document back into the Extended JSON the insert took) and checks that any exists, using `IBsonJsonConverter` from `Dilcore.MongoDB.NewtonsoftJson` to turn Extended JSON into BSON types. A record is stored flat: `_id`, `eTag`, `createdAt`, `updatedAt` and its fields at the root. The repository stores `id` as `_id` and answers it as `id`. A record id is unique in the tenant: before an insert, the repository claims it in the `_recordIds` collection (`_id` and `entity`) with one upsert, and an id claimed by another entity is a conflict. A claim without a record is left by a failed insert, and the same entity can use it. Records stored before the registry have no claim. A delete removes the record and then its claim, in that order: a record without a claim would let another entity take its id. If the second step fails, the delete answers an error, the record is gone and the claim stays, as after a failed insert. A link is the id of the related record, kept at the root of the record under the relationship name. `RecordLinkRepository` reads the records that link to others, and writes a record and the records that have to link to it in one transaction, so MongoDB has to run as a replica set. A record already linked to another existing record is refused. It creates an index for each link field once per tenant, entity and field; that of a one-to-one link is unique, and a refused write is a `LinkTakenError`. `DataStorageNames` builds database (`<storage-prefix>_data`) and collection (`<schemaName>`) names. `AddDataDatabase` registers the `Data` database with `TenantDatabasePrefixResolver`. The host registers `AddNewtonsoftJsonDocuments`.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
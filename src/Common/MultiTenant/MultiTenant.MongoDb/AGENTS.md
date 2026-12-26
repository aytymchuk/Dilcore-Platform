# MultiTenant.MongoDb

MongoDB tenant namespace resolution. `TenantDatabasePrefixResolver` implements `INamespacePrefixResolver` and returns the current tenant `StorageIdentifier` as the database prefix.

Stores use this so each tenant's documents stay in a tenant-specific database. Resolution fails when tenant context or the storage identifier is missing.

Terms: [../../../../GLOSSARY.md](../../../../GLOSSARY.md)

## Rules

- [Workflow](../../../../.rules/workflow.md)
- [Evaluation](../../../../.rules/evaluation.md)
- [Maintenance](../../../../.rules/maintenance.md)
- [Production](../../../../.rules/production.md)
- [Architecture](../../../../.rules/architecture.md)

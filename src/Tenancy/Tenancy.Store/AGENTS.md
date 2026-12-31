# Tenancy.Store

MongoDB persistence for tenants: `TenantRepository`, `TenantDocument`, and `TenantCollectionIndexInitializer`. The tenants collection enforces unique partial indexes on active `SystemName` (`tenants_system_name`) and `StorageIdentifier` (`tenants_storage_identifier`). Duplicate storage identifiers are mapped to `DuplicateStorageIdentifierError`, while duplicate system names remain generic duplicate key errors. Store implements `ITenantRepository` for list and lookup use cases and for tenant grain storage.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
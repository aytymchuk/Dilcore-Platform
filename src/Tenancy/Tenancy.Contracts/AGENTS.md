# Tenancy.Contracts

HTTP contracts for Tenancy: `TenantDto`, `CreateTenantDto`, `UpdateTenantDto`, and their validators, which share the name and description rules in `TenantTextRules`. `ETag`, the version of a tenant, is written as text, because a browser cannot hold every 64-bit number. WebApi.Client, Tenancy WebApi, and the UI share these shapes. They are distinct from the Orleans `TenantDto` in Actors.Abstractions. `StorageIdentifier` is internal and is not serialized.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
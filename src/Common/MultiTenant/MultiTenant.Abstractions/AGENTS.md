# MultiTenant.Abstractions

Tenant-context contracts: `ITenantContext`, `TenantContext`, `AppTenantInfo`, providers, and tenant constants. `TenantGrainKey` encodes and parses the tenant component of a compound Orleans grain key, and `GrainTenantExtensions` checks it against the tenant of the call. Stores and Core projects read the current tenant through these types.

Terms: [../../../../GLOSSARY.md](../../../../GLOSSARY.md)

## Rules

- [Workflow](../../../../.rules/workflow.md)
- [Evaluation](../../../../.rules/evaluation.md)
- [Maintenance](../../../../.rules/maintenance.md)
- [Production](../../../../.rules/production.md)
- [Architecture](../../../../.rules/architecture.md)
# Tenancy.Actors.Abstractions

`ITenantGrain` and grain contracts such as `CreateTenantGrainCommand`, `UpdateTenantGrainCommand`, `TenantDto`, `TenantCreationResult`, and `TenantUpdateResult`. The grain key is the tenant system name. The API host uses this surface, including tenant lookup for Finbuckle through `OrleansTenantStore`.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
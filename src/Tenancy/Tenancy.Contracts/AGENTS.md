# Tenancy.Contracts

HTTP contracts for Tenancy: `TenantDto`, `CreateTenantDto`, and `CreateTenantDtoValidator`. WebApi.Client, Tenancy WebApi, and the UI share these shapes. They are distinct from the Orleans `TenantDto` in Actors.Abstractions. `StorageIdentifier` is internal and is not serialized.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
# Tenancy.Actors

`TenantGrain`, `TenantState`, `StorageIdentifierGenerator`, and `TenantGrainStorage` implement tenant creation, reads, and changes of name and description. New tenants get a storage identifier made from up to 4 alphanumeric characters of the display name and the last 12 hex characters of the tenant id, and creation retries up to 5 times if storage reports a duplicate storage identifier. Existing tenants never have their identifier recalculated. A change has to name the current `ETag`. When storage holds a newer tenant, the grain refuses the change and reads the tenant again on the next call. Creation also assigns owner access through Identity `IUserGrain`. This project currently references Tenancy.Core because grain storage uses `ITenantRepository`.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
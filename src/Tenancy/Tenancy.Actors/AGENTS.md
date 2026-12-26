# Tenancy.Actors

`TenantGrain`, `TenantState`, and `TenantGrainStorage` implement tenant creation and reads. Creation also assigns owner access through Identity `IUserGrain`. This project currently references Tenancy.Core because grain storage uses `ITenantRepository`.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)

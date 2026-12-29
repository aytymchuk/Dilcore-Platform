# Tenancy.WebApi

Tenancy HTTP surface: create tenant, get tenant, list tenants, and current tenant, which can also be changed with `workspace.settings.update`. Create and list are outside current-tenant resolution; current-tenant reads and changes use the resolved tenant. The API host maps these endpoints.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
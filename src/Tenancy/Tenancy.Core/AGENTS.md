# Tenancy.Core

Tenancy use cases: create tenant, get tenant, update tenant, and list tenants. An update based on an outdated version fails with a conflict. `ITenantRepository` is the read and query abstraction. `VerifyUserRegisteredBehavior` uses Identity Actors.Abstractions so a tenant is created only for a registered user.

Core maps HTTP Contracts to grain commands and maps grain results back to Contracts.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
- [Core patterns](../../../.rules/core.md)
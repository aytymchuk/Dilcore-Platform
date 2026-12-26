# Identity.Domain

`User` is the platform account aggregate: internal id, external `IdentityId`, email, name, and `TenantAccess` entries. The project exists so user invariants stay independent of HTTP, Orleans, and MongoDB.

`TenantAccess` here is the domain shape of a user's membership and roles. Grain and store layers keep their own serializable copies of the same idea.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)

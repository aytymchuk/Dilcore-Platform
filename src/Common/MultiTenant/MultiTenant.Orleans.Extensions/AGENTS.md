# MultiTenant.Orleans.Extensions

Orleans filters and accessors that propagate tenant context across grain calls. `TenantGrainIdentity` reads the resource id and tenant id from a compound grain identity. The API host uses this so tenant-scoped grains run with the request tenant.

Terms: [../../../../GLOSSARY.md](../../../../GLOSSARY.md)

## Rules

- [Workflow](../../../../.rules/workflow.md)
- [Evaluation](../../../../.rules/evaluation.md)
- [Maintenance](../../../../.rules/maintenance.md)
- [Production](../../../../.rules/production.md)
- [Architecture](../../../../.rules/architecture.md)
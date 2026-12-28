# Authentication.Abstractions

User-context contracts: `IUserContext`, providers, resolvers, roles, permissions, and authentication exceptions. `RolePermissions` is the only place where a role name grants anything; a role it does not list grants nothing. Modules and hosts read the current user through these abstractions rather than HTTP or Orleans types.

Terms: [../../../../GLOSSARY.md](../../../../GLOSSARY.md)

## Rules

- [Workflow](../../../../.rules/workflow.md)
- [Evaluation](../../../../.rules/evaluation.md)
- [Maintenance](../../../../.rules/maintenance.md)
- [Production](../../../../.rules/production.md)
- [Architecture](../../../../.rules/architecture.md)
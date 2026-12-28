# Identity.Core

Identity use cases: `RegisterUserCommand`, `GetCurrentUserQuery` and `GetCurrentUserPermissionsQuery`, their handlers, and `ValidateUserEmailBehavior`. `IUserRepository` is the persistence abstraction implemented by Store.

Core orchestrates registration and current-user reads through `IUserGrain`. It does not own HTTP DTOs or Mongo documents.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
- [Core patterns](../../../.rules/core.md)
# Identity.Actors.Abstractions

`IUserGrain` is the cross-module Identity surface. Other modules use it to check registration, read tenant roles, list tenant access, and assign owner access. Grain DTOs such as `UserDto`, `UserResponse`, `UserCreationResult`, and `TenantAccess` are Orleans-serializable and distinct from HTTP Contracts types.

The grain key is the user id from the user context.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)

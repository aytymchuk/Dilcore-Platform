# Authentication.Http.Extensions

HTTP user-context provider and authentication registration for ASP.NET hosts. The API host uses this to resolve `IUserContext` from the current request and to accept Clerk bearer tokens. `AddPlatformAuthentication` registers the Clerk JWT scheme as the default and fails at startup without `Authority` and `Audience`. Clerk settings live in `ClerkSettings`. Endpoints declare what they need with `RequirePermission`.

Terms: [../../../../GLOSSARY.md](../../../../GLOSSARY.md)

## Rules

- [Workflow](../../../../.rules/workflow.md)
- [Evaluation](../../../../.rules/evaluation.md)
- [Maintenance](../../../../.rules/maintenance.md)
- [Production](../../../../.rules/production.md)
- [Architecture](../../../../.rules/architecture.md)
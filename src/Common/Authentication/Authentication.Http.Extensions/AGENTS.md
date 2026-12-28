# Authentication.Http.Extensions

HTTP user-context provider and authentication registration for ASP.NET hosts. The API host uses this to resolve `IUserContext` from the current request and to accept Auth0 and Clerk bearer tokens. `AddPlatformAuthentication` registers each configured provider and a selector scheme that forwards by token issuer. Clerk settings live in `ClerkSettings`. Endpoints declare what they need with `RequirePermission`.

Terms: [../../../../GLOSSARY.md](../../../../GLOSSARY.md)

## Rules

- [Workflow](../../../../.rules/workflow.md)
- [Evaluation](../../../../.rules/evaluation.md)
- [Maintenance](../../../../.rules/maintenance.md)
- [Production](../../../../.rules/production.md)
- [Architecture](../../../../.rules/architecture.md)
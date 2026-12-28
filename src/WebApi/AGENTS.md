# WebApi

API and Orleans host. `Program` composes authentication, tenant resolution, correlation, OpenAPI, Scalar, telemetry, module endpoints, and the co-hosted silo. Host-specific pieces include `UserTenantAuthorizeMiddleware`, `UserClaimsTransformation`, `GlobalExceptionHandler`, `OrleansTenantStore`, and `MongoDbSettings`. MongoDB is configured from `MongoDbSettings:ConnectionString`. The host accepts Auth0 and Clerk access tokens. Development docs sign in through Clerk when `AuthenticationSettings:Clerk:DocsClientId` is set.

`UserClaimsTransformation` removes every tenant, role and permission claim that came with a token, then adds them from the stored membership. A token proves who the caller is and grants nothing. A failed authorization policy answers 403 with `errorCode` `FORBIDDEN`, also when a protected endpoint is called without a tenant.

A tenant-scoped request must not show a caller whether a tenant exists. Without sign-in it gets 401. A signed-in user gets the same 403 for an unknown tenant as for one they cannot access, and 400 only when no tenant is named. So `UserTenantAuthorizeMiddleware` and authorization run before tenant enforcement. Creating a tenant still answers 409 for a taken name.

This project is the process entry for the platform API. Module `*.WebApi` libraries supply routes; they are not separate hosts.

Terms: [../../GLOSSARY.md](../../GLOSSARY.md)

## Rules

- [Workflow](../../.rules/workflow.md)
- [Evaluation](../../.rules/evaluation.md)
- [Maintenance](../../.rules/maintenance.md)
- [Production](../../.rules/production.md)
- [Architecture](../../.rules/architecture.md)
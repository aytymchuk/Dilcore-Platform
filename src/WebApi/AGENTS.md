# WebApi

API and Orleans host. `Program` composes authentication, tenant resolution, correlation, OpenAPI, Scalar, telemetry, module endpoints, and the co-hosted silo. Host-specific pieces include `UserTenantAuthorizeMiddleware`, `UserClaimsTransformation`, `GlobalExceptionHandler`, `OrleansTenantStore`, and `MongoDbSettings`. MongoDB is configured from `MongoDbSettings:ConnectionString`. The host accepts Auth0 and Clerk access tokens. Development docs sign in through Clerk when `AuthenticationSettings:Clerk:DocsClientId` is set.

This project is the process entry for the platform API. Module `*.WebApi` libraries supply routes; they are not separate hosts.

Terms: [../../GLOSSARY.md](../../GLOSSARY.md)

## Rules

- [Workflow](../../.rules/workflow.md)
- [Evaluation](../../.rules/evaluation.md)
- [Maintenance](../../.rules/maintenance.md)
- [Production](../../.rules/production.md)
- [Architecture](../../.rules/architecture.md)
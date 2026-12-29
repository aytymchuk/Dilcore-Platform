# WebApi.IntegrationTests

Full HTTP suite for user, tenant, and entity-definition endpoints, plus tenant isolation for entity definitions and legacy MongoDB index initialization. `EntityDefinitionETagJsonTests` reads raw JSON to check that the `ETag` is a string. Uses `CustomWebApplicationFactory`, mock authentication, `FakeUser`, Refit clients, and MongoDB Testcontainers. Grain helpers seed users, tenants and owners. Mock authentication claims no membership, so a test seeds it. Roles that cannot be assigned yet, such as Member, are saved through `IUserRepository` before the user's grain activates. `PermissionEnforcementTests` covers what each role may do. `JwtAuthenticationWebApplicationFactory` keeps the real Auth0 and Clerk JWT schemes and signs tokens with local RSA keys.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Testing](../../../.rules/testing.md)
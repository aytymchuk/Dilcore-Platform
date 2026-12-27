# WebApi.IntegrationTests

Full HTTP suite for user, tenant, and entity-definition endpoints, plus tenant isolation for entity definitions and legacy MongoDB index initialization. Uses `CustomWebApplicationFactory`, mock authentication, `FakeUser`, Refit clients, and MongoDB Testcontainers. Grain helpers seed users and tenants. `JwtAuthenticationWebApplicationFactory` keeps the real Auth0 and Clerk JWT schemes and signs tokens with local RSA keys.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Testing](../../../.rules/testing.md)
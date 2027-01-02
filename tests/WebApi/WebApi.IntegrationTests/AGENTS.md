# WebApi.IntegrationTests

Full HTTP suite for user, tenant, entity-definition and record endpoints, what an entity gets from its base (`EntityInheritanceEndpointTests`) and the relationship names it cannot take (`EntityInheritanceRelationshipEndpointTests`), plus tenant isolation for entity definitions and legacy MongoDB index initialization. `EntityDefinitionETagJsonTests` reads raw JSON to check that the `ETag` is a string. Uses `CustomWebApplicationFactory`, mock authentication, `FakeUser`, Refit clients, and MongoDB Testcontainers. Grain helpers seed users, tenants and owners. Mock authentication claims no membership, so a test seeds it. Roles that cannot be assigned yet, such as Member, are saved through `IUserRepository` before the user's grain activates. `PermissionEnforcementTests` covers what each role may do. `RecordCreationEndpointTests` creates records end to end and reads the stored documents, and `RecordReadEndpointTests` gets them, from grain state and from the database, and `RecordUpdateEndpointTests` changes parts of them, `RecordLinkEndpointTests` links records of related entities from both sides; `RecordEndpointTestBase` holds what they share. `PausingDeletionWebApplicationFactory` holds a deletion after its dependency check, to test what happens in between. `JwtAuthenticationWebApplicationFactory` keeps the real Clerk JWT scheme and signs tokens with local RSA keys.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Testing](../../../.rules/testing.md)
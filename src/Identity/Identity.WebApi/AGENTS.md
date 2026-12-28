# Identity.WebApi

Identity HTTP surface: `POST /users/register`, `GET /users/me` and `GET /users/me/permissions`. The first two are excluded from tenant resolution because they describe the platform user. The permissions belong to the current tenant, so that route resolves it and returns `{ tenant, permissions }`. The API host maps these endpoints; this library does not run as its own process.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
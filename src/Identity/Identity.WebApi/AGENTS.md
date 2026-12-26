# Identity.WebApi

Identity HTTP surface: `POST /users/register` and `GET /users/me`. The routes are excluded from tenant resolution because they describe the platform user, not a tenant workspace. The API host maps these endpoints; this library does not run as its own process.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)

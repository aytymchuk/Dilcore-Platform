# Identity.Actors

`UserGrain`, `UserState`, and `UserGrainStorage` implement the Identity actor. The grain registers users, returns profiles, and maintains tenant access and roles used by Tenancy and the API host.

This project currently references Identity.Core as well as Domain and Actors.Abstractions. Silo registration lives here for the API host.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)

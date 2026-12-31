# WebApi.Client

Packable Refit client `Dilcore.WebApi.Client`. Public clients are `IIdentityClient`, `ITenancyClient`, and `IBlueprintsClient`, registered through `AddPlatformApiClients`; `IDataClient` is an empty scaffold awaiting endpoints. Safe extensions wrap HTTP failures as platform results. The package depends on module Contracts and Results.Abstractions only.

Integration tests consume this client.

Terms: [../../GLOSSARY.md](../../GLOSSARY.md)

## Rules

- [Workflow](../../.rules/workflow.md)
- [Evaluation](../../.rules/evaluation.md)
- [Maintenance](../../.rules/maintenance.md)
- [Production](../../.rules/production.md)
- [Architecture](../../.rules/architecture.md)
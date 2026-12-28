# WebApp

Blazor Server UI host. It authenticates with Auth0, calls the platform through `WebApi.Client`, and keeps tenant and workspace navigation in WebApp services and MediatR features. MudBlazor supplies the component kit.

Most current UI lives in this project, including types under `Dilcore.WebApp.Components` namespaces.

Read-only: the React app and its BFF are replacing the Blazor app, and this project will be removed once all its functionality has been migrated. See [Architecture](../../../.rules/architecture.md#blazor-app-is-read-only).

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
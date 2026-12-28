# WebApp.Components

Razor class-library shell referenced by WebApp. It currently provides shared Razor imports rather than the bulk of the UI. The project exists so shared components can move out of the host without changing the UI host boundary.

Read-only: the React app and its BFF are replacing the Blazor app, and this project will be removed once all its functionality has been migrated. See [Architecture](../../../.rules/architecture.md#blazor-app-is-read-only).

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
# Blueprints.WebApi

Blueprints HTTP surface under `/blueprints/entity-definitions`, including references and `/tags`, the tags in use. Operations are tenant-scoped. Reading is open to every member; the six endpoints that change definitions or references require `workspace.blueprints.manage`. The API host maps these endpoints and registers Blueprints actors and storage.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
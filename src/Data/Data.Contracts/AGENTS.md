# Data.Contracts

The HTTP shape of the Data module. A record has no fixed DTO: it travels as a `JObject`, and `JObjectJsonConverter` is the System.Text.Json converter that the API and `WebApi.Client` both use for it. It keeps dates as text and numbers exact, and refuses duplicate names.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)
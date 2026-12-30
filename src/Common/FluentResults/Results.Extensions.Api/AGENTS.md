# Results.Extensions.Api

Maps `Result` failures and successes onto Minimal API HTTP responses and Problem Details. `errors` is a list of messages, or a map keyed by the `Path` of a `ValidationError` that has one. A `BlockedError` adds `blockers` (`total` and `items`) to the answer. Module WebApi libraries and the API host use this so endpoint error shapes stay consistent.

Terms: [../../../../GLOSSARY.md](../../../../GLOSSARY.md)

## Rules

- [Workflow](../../../../.rules/workflow.md)
- [Evaluation](../../../../.rules/evaluation.md)
- [Maintenance](../../../../.rules/maintenance.md)
- [Production](../../../../.rules/production.md)
- [Architecture](../../../../.rules/architecture.md)
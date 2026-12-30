# Results.Abstractions

Platform result and error types built on FluentResults: `AppError`, `ErrorType`, typed errors, and Problem Details helpers. An `AppError` may name the `Path` of the rejected value in the request. `ProblemDetailsConstants` holds the `errorCode` values, including those of refusals an app shows at a field or handles itself, such as a taken name. `BlockedError` is a conflict that lists what is in the way, as `Blocker` items with a total. Handlers, grains, and the API client use these types so failures have one vocabulary. Request validation failures use the Problem Details `errorCode` `DATA_VALIDATION_FAILED`.

Terms: [../../../../GLOSSARY.md](../../../../GLOSSARY.md)

## Rules

- [Workflow](../../../../.rules/workflow.md)
- [Evaluation](../../../../.rules/evaluation.md)
- [Maintenance](../../../../.rules/maintenance.md)
- [Production](../../../../.rules/production.md)
- [Architecture](../../../../.rules/architecture.md)
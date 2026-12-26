# Core patterns

Applies to `*.Core` projects.

## MediatR

Use `src/Common/MediatR/`:

- Commands implement `ICommand` or `ICommand<TResponse>`
- Queries implement `IQuery<TResponse>`
- Handlers implement the matching `ICommandHandler` or `IQueryHandler`
- Handlers return `Result` or `Result<T>`
- Register with `AddMediatRInfrastructure(assembly)`

## Behaviors over handler logic

Handlers call the grain or repository and return the result. Cross-cutting checks belong in `IPipelineBehavior<TRequest, TResponse>` registered for the specific command or query. If two behaviors share logic, make the behavior generic and reuse it.

Do not put existence checks, authorization, or validation in the handler when a behavior already exists or should exist.

## Actor-level decisions

Business invariants belong in the grain. Handlers orchestrate. State changes go through grain methods.

## Exceptions

Do not catch infrastructure exceptions around grain calls. Return business failures as `Result`. Keep handlers limited to mapping and returning results.

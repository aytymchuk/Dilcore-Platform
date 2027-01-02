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

## Request context

Inject the scoped `IUserContext` and `ITenantContext` and read them from the instance. The container resolves each once per scope, while every `Resolve()` call on `IUserContextResolver` or `ITenantContextResolver` builds the context again. Do not take a resolver in a handler or behavior. Resolvers are for singletons and for code that has to cope with a missing context through `TryResolve`.

## Actor-level decisions

Business invariants belong in the grain. Handlers orchestrate. State changes go through grain methods.

Add, remove, or edit a relationship through `IEntityRelationshipGrain`, not on the entity grain, so that two entity grains never wait for each other.

## Exceptions

Do not catch infrastructure exceptions around grain calls. The one exception is what follows a write that is already saved, such as telling grains to reload or reading what completes the answer: log the failure there, because failing the request would make the client repeat the write. Return business failures as `Result`. Keep handlers limited to mapping and returning results.
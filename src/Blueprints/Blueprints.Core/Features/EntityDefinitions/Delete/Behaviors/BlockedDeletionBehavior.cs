using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Results.Abstractions;
using MediatR;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete.Behaviors;

/// <summary>Refuses a deletion while anything depends on the entity, and lists all of it at once.</summary>
public class BlockedDeletionBehavior : IPipelineBehavior<DeleteEntityDefinitionCommand, Result>
{
    private const int MaxListedBlockers = 10;
    private const string BlockedMessage = "The entity cannot be deleted while other things depend on it.";

    private readonly IEntityDefinitionRepository _repository;
    private readonly IEnumerable<IEntityDependencySource> _sources;

    public BlockedDeletionBehavior(
        IEntityDefinitionRepository repository, IEnumerable<IEntityDependencySource> sources)
    {
        _repository = repository;
        _sources = sources;
    }

    public async Task<Result> Handle(
        DeleteEntityDefinitionCommand request,
        RequestHandlerDelegate<Result> next,
        CancellationToken cancellationToken)
    {
        var entity = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (entity.IsFailed)
        {
            return entity.ToResult();
        }

        // A missing entity is left to the handler, which answers that it was not found.
        var blockers = await FindBlockersAsync(entity.Value, cancellationToken);
        if (blockers.IsFailed)
        {
            return blockers.ToResult();
        }

        return blockers.Value.Count == 0 ? await next(cancellationToken) : Refuse(blockers.Value);
    }

    private async Task<Result<List<Blocker>>> FindBlockersAsync(
        EntityDefinition? entity, CancellationToken cancellationToken)
    {
        if (entity is null)
        {
            return Result.Ok(new List<Blocker>());
        }

        return Combine(await AskSourcesAsync(entity, cancellationToken));
    }

    // One after another: the sources share the scoped stores of the request.
    private async Task<List<Result<IReadOnlyList<Blocker>>>> AskSourcesAsync(
        EntityDefinition entity, CancellationToken cancellationToken)
    {
        var answers = new List<Result<IReadOnlyList<Blocker>>>();
        foreach (var source in _sources)
        {
            answers.Add(await source.FindAsync(entity, cancellationToken));
        }

        return answers;
    }

    private static Result<List<Blocker>> Combine(List<Result<IReadOnlyList<Blocker>>> answers)
    {
        var errors = answers.SelectMany(ErrorsOf).ToList();
        if (errors.Count > 0)
        {
            return Result.Fail<List<Blocker>>(errors);
        }

        return Result.Ok(answers.SelectMany(BlockersOf).ToList());

        static IEnumerable<IError> ErrorsOf(Result<IReadOnlyList<Blocker>> answer) => answer.Errors;

        static IReadOnlyList<Blocker> BlockersOf(Result<IReadOnlyList<Blocker>> answer) => answer.Value;
    }

    private static Result Refuse(List<Blocker> blockers) => Result.Fail(
        new BlockedError(BlockedMessage, blockers.Take(MaxListedBlockers).ToList(), blockers.Count));
}
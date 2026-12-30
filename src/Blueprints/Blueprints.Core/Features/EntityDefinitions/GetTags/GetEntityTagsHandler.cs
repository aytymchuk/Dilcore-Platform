using Dilcore.Blueprints.Core.Abstractions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.GetTags;

public class GetEntityTagsHandler : IQueryHandler<GetEntityTagsQuery, IReadOnlyList<string>>
{
    private readonly IEntityDefinitionRepository _repository;

    public GetEntityTagsHandler(IEntityDefinitionRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<string>>> Handle(
        GetEntityTagsQuery request, CancellationToken cancellationToken)
    {
        var tags = await _repository.GetTagsAsync(cancellationToken);
        if (tags.IsFailed)
        {
            return tags;
        }

        return Result.Ok<IReadOnlyList<string>>(Once(tags.Value));
    }

    // The filter ignores case, so tags that differ only in case are one choice.
    private static List<string> Once(IReadOnlyList<string> tags) =>
        tags.Order(StringComparer.Ordinal)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
}
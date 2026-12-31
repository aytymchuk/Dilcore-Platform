using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.MediatR.Abstractions;
using Dilcore.WebApi.Client.Clients;
using Dilcore.WebApi.Client.Extensions;
using Dilcore.WebApp.Bff.Errors;
using FluentResults;

namespace Dilcore.WebApp.Bff.Features.Blueprints.ListTags;

internal sealed class ListTagsQueryHandler(IBlueprintsClient client, ApiAnswers answers)
    : IQueryHandler<ListTagsQuery, TagChoicesResponse>
{
    public async Task<Result<TagChoicesResponse>> Handle(ListTagsQuery request, CancellationToken cancellationToken)
    {
        var answer = await client.SafeGetEntityTagsAsync(cancellationToken);

        return answers.Read<EntityTagsDto, TagChoicesResponse>(answer, TagChoicesResponse.From);
    }
}
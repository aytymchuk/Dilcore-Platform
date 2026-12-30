using Dilcore.MediatR.Abstractions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.ListTags;

internal sealed record ListTagsQuery : IQuery<TagChoicesResponse>;
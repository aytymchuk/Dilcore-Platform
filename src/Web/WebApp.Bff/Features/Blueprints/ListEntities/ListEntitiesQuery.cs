using Dilcore.MediatR.Abstractions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.ListEntities;

internal sealed record ListEntitiesQuery(int Page, EntityFilter Filter) : IQuery<EntityPageResponse>;
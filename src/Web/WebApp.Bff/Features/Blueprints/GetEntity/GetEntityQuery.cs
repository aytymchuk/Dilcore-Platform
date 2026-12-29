using Dilcore.MediatR.Abstractions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;

internal sealed record GetEntityQuery(Guid Id) : IQuery<EntityResponse>;
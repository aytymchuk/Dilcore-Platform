using Dilcore.MediatR.Abstractions;
using Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;

namespace Dilcore.WebApp.Bff.Features.Blueprints.UpdateRelationship;

internal sealed record UpdateRelationshipCommand(Guid Id, string SchemaName, UpdateRelationshipRequest Request)
    : ICommand<EntityResponse>;
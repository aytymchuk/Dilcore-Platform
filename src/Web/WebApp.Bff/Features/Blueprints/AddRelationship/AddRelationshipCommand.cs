using Dilcore.MediatR.Abstractions;
using Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;

namespace Dilcore.WebApp.Bff.Features.Blueprints.AddRelationship;

internal sealed record AddRelationshipCommand(Guid Id, AddRelationshipRequest Request) : ICommand<EntityResponse>;
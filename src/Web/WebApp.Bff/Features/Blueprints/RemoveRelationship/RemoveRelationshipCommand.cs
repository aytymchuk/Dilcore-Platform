using Dilcore.MediatR.Abstractions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.RemoveRelationship;

internal sealed record RemoveRelationshipCommand(Guid Id, string SchemaName) : ICommand<RemovedRelationshipResponse>;
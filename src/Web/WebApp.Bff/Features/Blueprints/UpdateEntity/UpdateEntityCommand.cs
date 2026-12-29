using Dilcore.MediatR.Abstractions;
using Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;

namespace Dilcore.WebApp.Bff.Features.Blueprints.UpdateEntity;

internal sealed record UpdateEntityCommand(Guid Id, UpdateEntityRequest Request) : ICommand<EntityResponse>;
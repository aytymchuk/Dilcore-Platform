using Dilcore.MediatR.Abstractions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.CreateEntity;

internal sealed record CreateEntityCommand(CreateEntityRequest Request) : ICommand<CreatedEntityResponse>;
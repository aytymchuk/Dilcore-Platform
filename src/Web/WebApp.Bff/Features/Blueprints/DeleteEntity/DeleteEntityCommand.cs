using Dilcore.MediatR.Abstractions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.DeleteEntity;

internal sealed record DeleteEntityCommand(Guid Id) : ICommand<DeletedEntityResponse>;
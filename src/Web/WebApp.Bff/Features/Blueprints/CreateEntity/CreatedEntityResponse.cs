using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.CreateEntity;

internal sealed record CreatedEntityResponse(Guid Id)
{
    public static CreatedEntityResponse From(EntityDefinitionDto entity) => new(entity.Id);
}
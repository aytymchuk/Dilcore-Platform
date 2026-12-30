using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;

/// <summary>The entity another one is based on.</summary>
/// <param name="Name">Empty when it cannot be read.</param>
internal sealed record BasedOnEntity(Guid Id, string Name)
{
    public static BasedOnEntity? From(EntityDefinitionDto entity)
    {
        if (entity.ExtendsEntityId is { } basisId)
        {
            return new BasedOnEntity(basisId, NameOf(basisId, entity.Bases));
        }

        return null;
    }

    private static string NameOf(Guid basisId, List<BaseEntityDto> bases)
    {
        var basis = bases.Find(candidate => candidate.EntityId == basisId);

        return basis?.EntityDisplayName ?? string.Empty;
    }
}
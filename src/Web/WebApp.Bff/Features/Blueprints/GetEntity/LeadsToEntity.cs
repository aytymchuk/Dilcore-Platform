using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;

/// <summary>The entity a relationship reaches through an entity in between.</summary>
internal sealed record LeadsToEntity(Guid EntityId, string EntityName)
{
    public static LeadsToEntity? From(LeadsToDto? leadsTo)
    {
        if (leadsTo is null)
        {
            return null;
        }

        return new LeadsToEntity(leadsTo.EntityId, leadsTo.EntityDisplayName);
    }
}
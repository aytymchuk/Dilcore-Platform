using Dilcore.Blueprints.Actors.Abstractions;

namespace Dilcore.Data.Core.Features.Records.Shared;

/// <summary>The definition of the entity a request is about.</summary>
public class EntitySchemaContext
{
    public EntityDefinitionGrainDto? Schema { get; set; }
}
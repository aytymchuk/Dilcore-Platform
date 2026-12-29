using Dilcore.Blueprints.Core.Abstractions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference;

public record AddEntityReferenceCommand : ICommand<EntityDefinition>, IEntityModelChange
{
    public required Guid EntityDefinitionId { get; init; }
    public string? SchemaName { get; init; }
    public required EntityReferenceType ReferenceType { get; init; }
    public required Guid RelatedEntityDefinitionId { get; init; }
    public string? Name { get; init; }
    public string? Description { get; init; }
    public string? ReverseSchemaName { get; init; }
    public string? ReverseName { get; init; }
    public string? ReverseDescription { get; init; }
}
using Dilcore.Blueprints.Core.Abstractions;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.UpdateReference;

public record UpdateEntityReferenceCommand : ICommand<EntityDefinition>, IEntityModelChange
{
    public Guid EntityDefinitionId { get; init; }
    public string SchemaName { get; init; } = string.Empty;
    public long ETag { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public required string ReverseName { get; init; }
    public string? ReverseDescription { get; init; }
}
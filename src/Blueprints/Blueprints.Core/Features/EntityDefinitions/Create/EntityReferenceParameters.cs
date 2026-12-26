namespace Dilcore.Blueprints.Core.Features.EntityDefinitions.Create;

public record EntityReferenceParameters
{
    public string? SchemaName { get; init; }
    public required EntityReferenceType ReferenceType { get; init; }
    public required Guid RelatedEntityDefinitionId { get; init; }
}

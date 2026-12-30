using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.AddRelationship;

/// <summary>A new relationship as the app sends it.</summary>
internal sealed record AddRelationshipRequest(
    string? Type,
    Guid EntityId,
    string? SchemaName,
    string? Name,
    string? Description,
    string? ReverseSchemaName,
    string? ReverseName,
    string? ReverseDescription)
{
    public CreateEntityReferenceDto ToDto() => new()
    {
        SchemaName = SchemaName,
        ReferenceType = Type ?? string.Empty,
        RelatedEntityDefinitionId = EntityId,
        Name = Name,
        Description = Description,
        ReverseSchemaName = ReverseSchemaName,
        ReverseName = ReverseName,
        ReverseDescription = ReverseDescription
    };
}
using Dilcore.WebApp.Bff.Features.Blueprints.AddRelationship;

namespace Dilcore.WebApp.Bff.Features.Blueprints.CreateEntity;

/// <summary>A new entity as the app sends it, with the relationships it starts with, if any.</summary>
internal sealed record CreateEntityRequest(
    string? Name,
    string? SchemaName,
    string? Description,
    bool BaseOnly,
    Guid? BasedOn,
    List<AddRelationshipRequest?>? Relationships)
{
    /// <summary>Whether the list has <c>null</c> in the place of a relationship.</summary>
    public bool HasGap() => Relationships is { } list && list.Contains(null);
}
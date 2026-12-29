namespace Dilcore.Blueprints.Domain.Entities;

/// <summary>The related entity and the texts of the other side of a relationship.</summary>
public record RelatedSide
{
    public required string EntityDisplayName { get; init; }
    public string? Name { get; init; }
    public string? Description { get; init; }
}
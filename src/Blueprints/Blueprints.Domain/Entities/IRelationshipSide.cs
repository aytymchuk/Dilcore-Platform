namespace Dilcore.Blueprints.Domain.Entities;

/// <summary>What identifies one side of a relationship and its counterpart.</summary>
public interface IRelationshipSide
{
    string SchemaName { get; }
    string? ReverseSchemaName { get; }
    Guid RelatedEntityDefinitionId { get; }
}
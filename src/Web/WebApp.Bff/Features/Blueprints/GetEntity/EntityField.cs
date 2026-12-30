using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.GetEntity;

/// <summary>A field of an entity, with the fields a group or a list holds.</summary>
internal sealed record EntityField(
    string SchemaName,
    string Name,
    string Type,
    string? Description,
    IReadOnlyList<EntityField>? Fields)
{
    public static EntityField From(FieldDefinitionDto field) => new(
        field.SchemaName,
        field.DisplayName,
        field.Type,
        field.Description,
        field.Fields is { Count: > 0 } nested ? nested.Select(From).ToList() : null);
}
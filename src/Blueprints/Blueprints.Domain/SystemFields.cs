using Dilcore.Blueprints.Domain.Entities.Fields;

namespace Dilcore.Blueprints.Domain;

/// <summary>Platform-managed fields present on every entity definition. Read only and never persisted.</summary>
public static class SystemFields
{
    public static readonly IReadOnlyList<FieldDefinition> All =
    [
        new() { SchemaName = "id", DisplayName = "Id", Type = FieldType.Identifier },
        new() { SchemaName = "eTag", DisplayName = "ETag", Type = FieldType.String },
        new() { SchemaName = "createdAt", DisplayName = "Created At", Type = FieldType.DateTime },
        new() { SchemaName = "updatedAt", DisplayName = "Updated At", Type = FieldType.DateTime }
    ];
}
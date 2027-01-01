using Dilcore.Blueprints.Domain.Entities.Fields;

namespace Dilcore.Blueprints.Domain;

/// <summary>Platform-managed fields present on every entity definition. Read only and never persisted.</summary>
public static class SystemFields
{
    public static readonly IReadOnlyList<FieldDefinition> All =
    [
        new() { SchemaName = SystemFieldNames.Id, DisplayName = "Id", Type = FieldType.Identifier },
        new() { SchemaName = SystemFieldNames.ETag, DisplayName = "ETag", Type = FieldType.String },
        new() { SchemaName = SystemFieldNames.CreatedAt, DisplayName = "Created At", Type = FieldType.DateTime },
        new() { SchemaName = SystemFieldNames.UpdatedAt, DisplayName = "Updated At", Type = FieldType.DateTime }
    ];
}
namespace Dilcore.Blueprints.Actors.Tests;

internal static class EntityDefinitionGrainCommands
{
    public static CreateEntityDefinitionGrainCommand Create(
        string displayName = "Customer Profile",
        string? description = "Stores customer data",
        bool isAbstract = false,
        Guid? extendsEntityId = null,
        FieldDefinitionGrainDto[]? fields = null,
        string[]? tags = null,
        EntityReferenceGrainParameter[]? references = null,
        string? schemaName = null) => new()
        {
            DisplayName = displayName,
            Description = description,
            IsAbstract = isAbstract,
            ExtendsEntityId = extendsEntityId,
            Fields = fields ?? [],
            Tags = tags ?? [],
            References = references ?? [],
            SchemaName = schemaName
        };
}

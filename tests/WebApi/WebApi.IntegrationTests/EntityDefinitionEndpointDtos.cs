using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Create;
using Dilcore.Blueprints.Contracts.EntityDefinitions.Update;

namespace Dilcore.WebApi.IntegrationTests;

internal static class EntityDefinitionEndpointDtos
{
    public static CreateEntityDefinitionDto NewCreateDto(
        string? displayName = null,
        string? description = null,
        List<FieldDefinitionDto>? fields = null,
        bool isAbstract = false,
        Guid? extendsEntityId = null,
        List<string>? tags = null,
        string? schemaName = null)
    {
        return new CreateEntityDefinitionDto
        {
            DisplayName = displayName ?? $"Entity {Guid.CreateVersion7():N}",
            Description = description ?? "Test entity",
            Fields = fields ?? [],
            IsAbstract = isAbstract,
            ExtendsEntityId = extendsEntityId,
            Tags = tags ?? [],
            SchemaName = schemaName
        };
    }

    public static FieldDefinitionDto Field(
        string displayName,
        string type,
        string? schemaName = null,
        List<FieldDefinitionDto>? fields = null)
    {
        return new FieldDefinitionDto
        {
            DisplayName = displayName,
            Type = type,
            SchemaName = schemaName ?? string.Empty,
            Fields = fields
        };
    }

    public static CreateEntityReferenceDto Reference(
        Guid relatedEntityDefinitionId,
        string referenceType,
        string? schemaName = null)
    {
        return new CreateEntityReferenceDto
        {
            SchemaName = schemaName,
            ReferenceType = referenceType,
            RelatedEntityDefinitionId = relatedEntityDefinitionId
        };
    }

    public static UpdateEntityDefinitionDto Update(
        long eTag,
        string? displayName = null,
        string? description = null,
        List<FieldDefinitionDto>? fields = null,
        List<string>? tags = null)
    {
        return new UpdateEntityDefinitionDto
        {
            ETag = eTag,
            DisplayName = displayName,
            Description = description,
            Fields = fields ?? [],
            Tags = tags ?? []
        };
    }
}

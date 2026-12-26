namespace Dilcore.Blueprints.Actors.Tests;

internal static class FieldDefinitionGrainDtoFactory
{
    public static FieldDefinitionGrainDto Create(
        string schemaName,
        string displayName,
        string type,
        FieldDefinitionGrainDto[]? fields = null)
    {
        return new FieldDefinitionGrainDto
        {
            SchemaName = schemaName,
            DisplayName = displayName,
            Type = type,
            Fields = fields
        };
    }

    public static FieldDefinitionGrainDto[] StringFields(int count, string schemaPrefix, string displayPrefix)
    {
        return Enumerable.Range(0, count)
            .Select(CreateIndexedStringField)
            .ToArray();

        FieldDefinitionGrainDto CreateIndexedStringField(int i)
        {
            return Create($"{schemaPrefix}{i}", $"{displayPrefix} {i}", "String");
        }
    }
}

using Dilcore.Blueprints.Domain.Entities.Fields;

namespace Dilcore.Blueprints.Actors.Abstractions;

public static class FieldDefinitionMapper
{
    public static FieldDefinition ToFieldDefinition(FieldDefinitionGrainDto dto) =>
        IsComplexType(dto.Type)
            ? new ComplexFieldDefinition
            {
                SchemaName = dto.SchemaName,
                DisplayName = dto.DisplayName,
                Type = Enum.Parse<FieldType>(dto.Type, ignoreCase: true),
                Description = dto.Description,
                Fields = (dto.Fields ?? []).Select(ToFieldDefinition).ToList()
            }
            : new FieldDefinition
            {
                SchemaName = dto.SchemaName,
                DisplayName = dto.DisplayName,
                Type = Enum.Parse<FieldType>(dto.Type, ignoreCase: true),
                Description = dto.Description
            };

    public static FieldDefinitionGrainDto ToGrainDto(FieldDefinition field) =>
        new()
        {
            SchemaName = field.SchemaName,
            DisplayName = field.DisplayName,
            Type = field.Type.ToString(),
            Description = field.Description,
            Fields = field is ComplexFieldDefinition complex ? ToGrainDtos(complex.Fields) : null
        };

    public static FieldDefinitionGrainDto[] ToGrainDtos(IEnumerable<FieldDefinition> fields) =>
        fields.Select(ToGrainDto).ToArray();

    public static bool IsComplexType(string type) =>
        type is nameof(FieldType.Object) or nameof(FieldType.Array);
}
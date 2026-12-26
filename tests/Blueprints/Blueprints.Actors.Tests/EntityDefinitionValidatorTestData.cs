using Dilcore.Blueprints.Domain;

namespace Dilcore.Blueprints.Actors.Tests;

internal static class EntityDefinitionValidatorTestData
{
    public static FieldDefinitionGrainDto[] TooManyNestedFields()
    {
        var nestedFields = FieldDefinitionGrainDtoFactory.StringFields(
            EntityDefinitionLimits.MaxFieldsPerLevel + 1,
            "nested",
            "Nested");

        return [FieldDefinitionGrainDtoFactory.Create("parent", "Parent", "Object", nestedFields)];
    }

    public static FieldDefinitionGrainDto BuildNested(int depth)
    {
        if (depth >= EntityDefinitionLimits.MaxNestingDepth + 1)
        {
            return FieldDefinitionGrainDtoFactory.Create("leaf", "Leaf", "String");
        }

        return FieldDefinitionGrainDtoFactory.Create(
            $"level{depth}",
            $"Level {depth}",
            "Object",
            [BuildNested(depth + 1)]);
    }

    public static FieldDefinitionGrainDto[] ValidAddress()
    {
        return
        [
            FieldDefinitionGrainDtoFactory.Create(
                "address",
                "Address",
                "Object",
                [FieldDefinitionGrainDtoFactory.Create("street", "Street", "String")])
        ];
    }
}

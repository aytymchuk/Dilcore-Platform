using Dilcore.Blueprints.Contracts.EntityDefinitions;

namespace Dilcore.WebApi.IntegrationTests;

internal static class EntityDefinitionEndpointFields
{
    public static List<FieldDefinitionDto> NestedAddressFields()
    {
        return
        [
            EntityDefinitionEndpointDtos.Field("Email Address", "String"),
            EntityDefinitionEndpointDtos.Field("Address", "Object", fields:
            [
                EntityDefinitionEndpointDtos.Field("City", "String")
            ])
        ];
    }

    public static List<FieldDefinitionDto> PrimitiveFields()
    {
        return
        [
            EntityDefinitionEndpointDtos.Field("Text Field", "String"),
            EntityDefinitionEndpointDtos.Field("Number Field", "Number"),
            EntityDefinitionEndpointDtos.Field("Bool Field", "Boolean"),
            EntityDefinitionEndpointDtos.Field("Date Field", "DateTime"),
            EntityDefinitionEndpointDtos.Field("File Field", "File"),
            EntityDefinitionEndpointDtos.Field("Id Field", "Identifier")
        ];
    }

    public static FieldDefinitionDto ArrayTagsField()
    {
        return EntityDefinitionEndpointDtos.Field("Tags List", "Array", fields:
        [
            EntityDefinitionEndpointDtos.Field("Tag Value", "String")
        ]);
    }

    public static FieldDefinitionDto DeepRootField()
    {
        return EntityDefinitionEndpointDtos.Field("Root Object", "Object", fields:
        [
            EntityDefinitionEndpointDtos.Field("Items Array", "Array", fields:
            [
                EntityDefinitionEndpointDtos.Field("Item Detail", "Object", fields:
                [
                    EntityDefinitionEndpointDtos.Field("Item Name", "String")
                ])
            ])
        ]);
    }

    public static FieldDefinitionDto NestedBeyondMaxDepth()
    {
        var deepField = EntityDefinitionEndpointDtos.Field("Leaf", "String");
        for (var i = 0; i < 5; i++)
        {
            deepField = EntityDefinitionEndpointDtos.Field($"Level{i}", "Object", fields: [deepField]);
        }

        return deepField;
    }

    public static List<FieldDefinitionDto> TooManyTopLevelFields()
    {
        return Enumerable.Range(0, 101)
            .Select(CreateTopLevelField)
            .ToList();
    }

    public static List<FieldDefinitionDto> TooManyNestedFields()
    {
        var nestedFields = Enumerable.Range(0, 51)
            .Select(CreateNestedField)
            .ToList();

        return [EntityDefinitionEndpointDtos.Field("Parent", "Object", fields: nestedFields)];
    }

    private static FieldDefinitionDto CreateTopLevelField(int index) =>
        EntityDefinitionEndpointDtos.Field($"Field{index}xx", "String");

    private static FieldDefinitionDto CreateNestedField(int index) =>
        EntityDefinitionEndpointDtos.Field($"Nested{index}xx", "String");
}

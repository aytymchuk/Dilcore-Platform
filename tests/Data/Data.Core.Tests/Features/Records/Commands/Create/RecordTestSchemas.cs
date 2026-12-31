namespace Dilcore.Data.Core.Tests.Features.Records.Commands.Create;

internal static class RecordTestSchemas
{
    public static FieldDefinitionGrainDto Scalar(string name, RecordFieldType type) =>
        new()
        {
            SchemaName = name,
            DisplayName = name,
            Type = type.ToString()
        };

    public static FieldDefinitionGrainDto Complex(string name, RecordFieldType type, params FieldDefinitionGrainDto[] fields) =>
        new()
        {
            SchemaName = name,
            DisplayName = name,
            Type = type.ToString(),
            Fields = fields
        };

    public static EntitySchemaGrainDto Entity(string schemaName, bool isAbstract = false, params FieldDefinitionGrainDto[] fields) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            SchemaName = schemaName,
            DisplayName = schemaName,
            IsAbstract = isAbstract,
            Fields = fields
        };

    public static FieldDefinitionGrainDto[] OrderFields() =>
    [
        Scalar("title", RecordFieldType.String),
        Scalar("total", RecordFieldType.Number),
        Scalar("paid", RecordFieldType.Boolean),
        Scalar("orderedAt", RecordFieldType.DateTime),
        Scalar("customerId", RecordFieldType.Identifier),
        Scalar("attachment", RecordFieldType.File),
        Complex("address", RecordFieldType.Object, Scalar("city", RecordFieldType.String), Scalar("zip", RecordFieldType.String)),
        Complex("items", RecordFieldType.Array, Scalar("sku", RecordFieldType.String), Scalar("price", RecordFieldType.Number))
    ];
}
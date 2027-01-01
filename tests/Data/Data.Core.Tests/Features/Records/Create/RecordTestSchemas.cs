using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Tests.Features.Records.Create;

internal static class RecordTestSchemas
{
    public static FieldDefinitionGrainDto Scalar(string name, FieldType type) =>
        new()
        {
            SchemaName = name,
            DisplayName = name,
            Type = type.ToString()
        };

    public static FieldDefinitionGrainDto Complex(string name, FieldType type, params FieldDefinitionGrainDto[] fields) =>
        new()
        {
            SchemaName = name,
            DisplayName = name,
            Type = type.ToString(),
            Fields = fields
        };

    public static EntityDefinitionGrainDto Entity(string schemaName, bool isAbstract = false, params FieldDefinitionGrainDto[] fields) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            SchemaName = schemaName,
            DisplayName = schemaName,
            IsAbstract = isAbstract,
            Fields = fields
        };

    /// <summary>Reads a body as the API does: dates stay text and numbers keep their precision.</summary>
    public static JObject Read(string json)
    {
        using var reader = new JsonTextReader(new StringReader(json))
        {
            DateParseHandling = DateParseHandling.None,
            FloatParseHandling = FloatParseHandling.Decimal
        };
        return JObject.Load(reader);
    }

    public static FieldDefinitionGrainDto[] OrderFields() =>
    [
        Scalar("title", FieldType.String),
        Scalar("total", FieldType.Number),
        Scalar("paid", FieldType.Boolean),
        Scalar("orderedAt", FieldType.DateTime),
        Scalar("customerId", FieldType.Identifier),
        Scalar("attachment", FieldType.File),
        Complex("address", FieldType.Object, Scalar("city", FieldType.String), Scalar("zip", FieldType.String)),
        Complex("items", FieldType.Array, Scalar("sku", FieldType.String), Scalar("price", FieldType.Number))
    ];
}
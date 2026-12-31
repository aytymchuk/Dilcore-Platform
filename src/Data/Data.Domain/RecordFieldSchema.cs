namespace Dilcore.Data.Domain;

public record RecordFieldSchema(
    string SchemaName,
    RecordFieldType Type,
    IReadOnlyList<RecordFieldSchema> Fields)
{
    public RecordFieldSchema(string schemaName, RecordFieldType type)
        : this(schemaName, type, [])
    {
    }
}
namespace Dilcore.Data.Actors.Abstractions.Serialization;

[RegisterConverter]
public sealed class RecordFieldSchemaSurrogateConverter : IConverter<RecordFieldSchema, RecordFieldSchemaSurrogate>
{
    public RecordFieldSchema ConvertFromSurrogate(in RecordFieldSchemaSurrogate surrogate)
    {
        return new RecordFieldSchema(surrogate.SchemaName, surrogate.Type, surrogate.Fields ?? []);
    }

    public RecordFieldSchemaSurrogate ConvertToSurrogate(in RecordFieldSchema value)
    {
        return new RecordFieldSchemaSurrogate
        {
            SchemaName = value.SchemaName,
            Type = value.Type,
            Fields = value.Fields as RecordFieldSchema[] ?? value.Fields.ToArray()
        };
    }
}
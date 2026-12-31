using Dilcore.Blueprints.Actors.Abstractions;
using Dilcore.Data.Domain;

namespace Dilcore.Data.Core.Features.Records.Commands.Create;

internal static class RecordFieldSchemaMapper
{
    public static RecordFieldSchema[] MapAll(IReadOnlyList<FieldDefinitionGrainDto> fields) =>
        fields.Select(MapOne).ToArray();

    private static RecordFieldSchema MapOne(FieldDefinitionGrainDto field)
    {
        var type = Enum.Parse<RecordFieldType>(field.Type, ignoreCase: true);
        var nested = field.Fields is { Length: > 0 } ? MapAll(field.Fields) : [];
        return new RecordFieldSchema(field.SchemaName, type, nested);
    }
}
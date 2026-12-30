namespace Dilcore.Blueprints.Actors;

internal static class FieldPaths
{
    private const char Separator = '.';

    public static string Join(string prefix, string schemaName) =>
        prefix.Length == 0 ? schemaName : $"{prefix}{Separator}{schemaName}";

    /// <summary>Every field at any depth, each one before the fields it holds.</summary>
    public static IEnumerable<FieldEntry> Walk(IReadOnlyList<FieldDefinitionGrainDto> fields) =>
        Walk(fields, string.Empty, string.Empty);

    private static IEnumerable<FieldEntry> Walk(
        IReadOnlyList<FieldDefinitionGrainDto> fields,
        string prefix,
        string parent)
    {
        return fields.SelectMany(WalkField);

        IEnumerable<FieldEntry> WalkField(FieldDefinitionGrainDto field, int index)
        {
            var path = Join(prefix, field.SchemaName);
            var location = FieldLocation.At(parent, index);

            return Walk(field.Fields ?? [], path, location).Prepend(new FieldEntry(path, location, field));
        }
    }
}
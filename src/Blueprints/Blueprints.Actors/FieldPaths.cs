namespace Dilcore.Blueprints.Actors;

internal static class FieldPaths
{
    private const char Separator = '.';

    public static string Join(string prefix, string schemaName) =>
        prefix.Length == 0 ? schemaName : $"{prefix}{Separator}{schemaName}";

    /// <summary>Every field with its path, at any depth.</summary>
    public static IEnumerable<(string Path, FieldDefinitionGrainDto Field)> Walk(
        IReadOnlyList<FieldDefinitionGrainDto> fields,
        string prefix = "")
    {
        return fields.SelectMany(WalkField);

        IEnumerable<(string Path, FieldDefinitionGrainDto Field)> WalkField(FieldDefinitionGrainDto field)
        {
            var path = Join(prefix, field.SchemaName);
            return Walk(field.Fields ?? [], path).Prepend((path, field));
        }
    }
}
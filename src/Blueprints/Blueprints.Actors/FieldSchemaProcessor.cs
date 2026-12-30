using Dilcore.Blueprints.Domain;

namespace Dilcore.Blueprints.Actors;

internal static class FieldSchemaProcessor
{
    public static List<FieldDefinitionGrainDto> GenerateSchemaNames(IReadOnlyList<FieldDefinitionGrainDto> fields) =>
        GenerateLevel(fields, string.Empty);

    /// <summary>
    /// Merges incoming fields with existing fields. A field matched by SchemaName keeps it. A new field gets
    /// its given name, or one generated from its DisplayName that no removed field has used.
    /// </summary>
    public static List<FieldDefinitionGrainDto> MergeWithExisting(
        IReadOnlyList<FieldDefinitionGrainDto> incoming,
        IReadOnlyList<FieldDefinitionGrainDto> existing,
        IReadOnlyCollection<string>? retiredPaths = null) =>
        MergeLevel(incoming, FieldLevel.Root(existing, retiredPaths ?? []), string.Empty);

    /// <summary>The first field whose schema name another field of its level already has.</summary>
    public static FieldEntry? FindDuplicate(IReadOnlyList<FieldDefinitionGrainDto> fields)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return FieldPaths.Walk(fields).FirstOrDefault(IsRepeated);

        bool IsRepeated(FieldEntry entry) => seen.Add(entry.Path) == false;
    }

    public static FieldEntry? FindReserved(IReadOnlyList<FieldDefinitionGrainDto> fields) =>
        FieldPaths.Walk(fields).FirstOrDefault(IsReserved);

    /// <summary>
    /// Validates field schema name integrity: duplicates within one level and reserved names at any depth.
    /// Returns a validation error or <c>null</c> if all names are valid.
    /// </summary>
    public static FieldError? ValidateSchemaNames(IReadOnlyList<FieldDefinitionGrainDto> fields)
    {
        if (FindDuplicate(fields) is { } duplicate)
        {
            return new FieldError(duplicate.Location, $"Duplicate field schema name '{duplicate.Field.SchemaName}'.");
        }

        return FormatReservedSchemaNameError(FindReserved(fields));
    }

    /// <summary>Compares fields by their paths and reports their names, so that the same name on another level does not hide a change.</summary>
    public static FieldChanges ComputeChanges(
        IReadOnlyList<FieldDefinitionGrainDto> oldFields,
        IReadOnlyList<FieldDefinitionGrainDto> newFields) =>
        new(Added: NamesMissingFrom(newFields, oldFields), Removed: NamesMissingFrom(oldFields, newFields));

    private static List<FieldDefinitionGrainDto> GenerateLevel(
        IReadOnlyList<FieldDefinitionGrainDto> fields,
        string parent)
    {
        return fields.Select(GenerateField).ToList();

        FieldDefinitionGrainDto GenerateField(FieldDefinitionGrainDto field, int index) =>
            GenerateNames(field, FieldLocation.At(parent, index));
    }

    private static FieldDefinitionGrainDto GenerateNames(FieldDefinitionGrainDto field, string location)
    {
        return field with
        {
            SchemaName = NameAt(location, ResolveName),
            Fields = field.Fields is { Length: > 0 }
                ? GenerateLevel(field.Fields, location).ToArray()
                : field.Fields
        };

        string ResolveName() => SchemaNameGenerator.Resolve(field.SchemaName, field.DisplayName);
    }

    private static string NameAt(string location, Func<string> resolve)
    {
        try
        {
            return resolve();
        }
        catch (ArgumentException ex)
        {
            throw new FieldSchemaNameException(location, ex);
        }
    }

    private static List<FieldDefinitionGrainDto> MergeLevel(
        IReadOnlyList<FieldDefinitionGrainDto> incoming,
        FieldLevel level,
        string parent)
    {
        return incoming.Select(MergeIncomingField).ToList();

        FieldDefinitionGrainDto MergeIncomingField(FieldDefinitionGrainDto field, int index) =>
            MergeField(field, level, FieldLocation.At(parent, index));
    }

    private static bool IsReserved(FieldEntry entry) => SchemaNameGenerator.IsReserved(entry.Field.SchemaName);

    private static List<string> NamesMissingFrom(
        IReadOnlyList<FieldDefinitionGrainDto> fields,
        IReadOnlyList<FieldDefinitionGrainDto> others)
    {
        var otherPaths = FieldPaths.Walk(others).Select(PathOf).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return FieldPaths.Walk(fields).Where(IsMissing).Select(NameOf).ToList();

        bool IsMissing(FieldEntry entry) => otherPaths.Contains(entry.Path) == false;
    }

    private static string PathOf(FieldEntry entry) => entry.Path;

    private static string NameOf(FieldEntry entry) => entry.Field.SchemaName;

    private static FieldDefinitionGrainDto MergeField(FieldDefinitionGrainDto field, FieldLevel level, string location)
    {
        var schemaName = NameAt(location, ResolveName);

        return field with
        {
            SchemaName = schemaName,
            Fields = field.Fields is { Length: > 0 }
                ? MergeLevel(field.Fields, level.Below(schemaName), location).ToArray()
                : field.Fields
        };

        string ResolveName() => ResolveSchemaName(field, level);
    }

    private static string ResolveSchemaName(FieldDefinitionGrainDto field, FieldLevel level)
    {
        if (string.IsNullOrWhiteSpace(field.SchemaName))
        {
            return level.Suggest(SchemaNameGenerator.Generate(field.DisplayName), field.DisplayName);
        }

        return ResolveGivenSchemaName(field.SchemaName, level);
    }

    private static string ResolveGivenSchemaName(string schemaName, FieldLevel level)
    {
        if (level.Find(schemaName) is { } existing)
        {
            return existing.SchemaName;
        }

        var resolved = SchemaNameGenerator.Resolve(schemaName, schemaName);
        return level.Find(resolved)?.SchemaName ?? resolved;
    }

    private static FieldError? FormatReservedSchemaNameError(FieldEntry? reserved)
    {
        if (reserved is not null)
        {
            return new FieldError(reserved.Location, $"Field schema name '{reserved.Field.SchemaName}' is reserved.");
        }

        return null;
    }
}
using Dilcore.Blueprints.Domain;

namespace Dilcore.Blueprints.Actors;

internal static class FieldSchemaProcessor
{
    public static List<FieldDefinitionGrainDto> GenerateSchemaNames(IReadOnlyList<FieldDefinitionGrainDto> fields) =>
        fields.Select(f => f with
        {
            SchemaName = SchemaNameGenerator.Resolve(f.SchemaName, f.DisplayName),
            Fields = f.Fields is { Length: > 0 }
                ? GenerateSchemaNames(f.Fields).ToArray()
                : f.Fields
        }).ToList();

    /// <summary>
    /// Merges incoming fields with existing fields. A field matched by SchemaName keeps it. A new field gets
    /// its given name, or one generated from its DisplayName that no removed field has used.
    /// </summary>
    public static List<FieldDefinitionGrainDto> MergeWithExisting(
        IReadOnlyList<FieldDefinitionGrainDto> incoming,
        IReadOnlyList<FieldDefinitionGrainDto> existing,
        IReadOnlyCollection<string>? retiredPaths = null) =>
        MergeLevel(incoming, FieldLevel.Root(existing, retiredPaths ?? []));

    public static string? FindDuplicate(IReadOnlyList<FieldDefinitionGrainDto> fields)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return fields
            .Select(FindDuplicateHereOrBelow)
            .FirstOrDefault(duplicate => duplicate is not null);

        string? FindDuplicateHereOrBelow(FieldDefinitionGrainDto field) => FindDuplicateInField(field, seen);
    }

    private static List<FieldDefinitionGrainDto> MergeLevel(
        IReadOnlyList<FieldDefinitionGrainDto> incoming,
        FieldLevel level)
    {
        return incoming.Select(MergeIncomingField).ToList();

        FieldDefinitionGrainDto MergeIncomingField(FieldDefinitionGrainDto field) => MergeField(field, level);
    }

    private static string? FindDuplicateInField(FieldDefinitionGrainDto field, HashSet<string> seen)
    {
        if (seen.Add(field.SchemaName))
        {
            return FindDuplicateInNestedFields(field);
        }

        return field.SchemaName;
    }

    private static string? FindDuplicateInNestedFields(FieldDefinitionGrainDto field)
    {
        if (field.Fields is { Length: > 0 })
        {
            return FindDuplicate(field.Fields);
        }

        return null;
    }

    public static string? FindReserved(IReadOnlyList<FieldDefinitionGrainDto> fields) =>
        fields
            .Select(FindReservedInField)
            .FirstOrDefault(reserved => reserved is not null);

    private static string? FindReservedInField(FieldDefinitionGrainDto field)
    {
        if (SchemaNameGenerator.IsReserved(field.SchemaName))
        {
            return field.SchemaName;
        }

        return FindReservedInNestedFields(field);
    }

    private static string? FindReservedInNestedFields(FieldDefinitionGrainDto field)
    {
        if (field.Fields is not { Length: > 0 })
        {
            return null;
        }

        return FindReserved(field.Fields);
    }

    /// <summary>
    /// Validates field schema name integrity: duplicates within one level and reserved names at any depth.
    /// Returns a validation error message or <c>null</c> if all names are valid.
    /// </summary>
    public static string? ValidateSchemaNames(IReadOnlyList<FieldDefinitionGrainDto> fields)
    {
        if (FindDuplicate(fields) is { } duplicate)
        {
            return $"Duplicate field schema name '{duplicate}'.";
        }

        return FormatReservedSchemaNameError(FindReserved(fields));
    }

    public static FieldChanges ComputeChanges(
        IReadOnlyList<FieldDefinitionGrainDto> oldFields,
        IReadOnlyList<FieldDefinitionGrainDto> newFields)
    {
        var oldNames = CollectSchemaNames(oldFields);
        var newNames = CollectSchemaNames(newFields);

        return new FieldChanges(
            Added: newNames.Except(oldNames, StringComparer.OrdinalIgnoreCase).ToList(),
            Removed: oldNames.Except(newNames, StringComparer.OrdinalIgnoreCase).ToList());
    }

    private static HashSet<string> CollectSchemaNames(IReadOnlyList<FieldDefinitionGrainDto> fields)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        CollectSchemaNamesRecursive(fields, result);
        return result;
    }

    private static void CollectSchemaNamesRecursive(
        IReadOnlyList<FieldDefinitionGrainDto> fields, HashSet<string> result)
    {
        foreach (var field in fields)
        {
            CollectSchemaNamesFromField(field, result);
        }
    }

    private static void CollectSchemaNamesFromField(FieldDefinitionGrainDto field, HashSet<string> result)
    {
        result.Add(field.SchemaName);
        CollectNestedSchemaNames(field, result);
    }

    private static void CollectNestedSchemaNames(FieldDefinitionGrainDto field, HashSet<string> result)
    {
        if (field.Fields is not { Length: > 0 })
        {
            return;
        }

        CollectSchemaNamesRecursive(field.Fields, result);
    }

    private static FieldDefinitionGrainDto MergeField(FieldDefinitionGrainDto field, FieldLevel level)
    {
        var schemaName = ResolveSchemaName(field, level);

        return field with
        {
            SchemaName = schemaName,
            Fields = field.Fields is { Length: > 0 }
                ? MergeLevel(field.Fields, level.Below(schemaName)).ToArray()
                : field.Fields
        };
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

    private static string? FormatReservedSchemaNameError(string? reserved)
    {
        if (reserved is not null)
        {
            return $"Field schema name '{reserved}' is reserved.";
        }

        return null;
    }
}
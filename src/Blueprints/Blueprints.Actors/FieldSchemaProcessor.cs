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
    /// Merges incoming fields with existing fields. Existing fields (matched by SchemaName)
    /// preserve their SchemaName. New fields get SchemaNames generated from DisplayName.
    /// </summary>
    public static List<FieldDefinitionGrainDto> MergeWithExisting(
        IReadOnlyList<FieldDefinitionGrainDto> incoming,
        IReadOnlyList<FieldDefinitionGrainDto> existing)
    {
        var existingBySchema = existing
            .GroupBy(GetSchemaName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(GetGroupKey, GetFirstField, StringComparer.OrdinalIgnoreCase);
        return incoming.Select(MergeIncomingField).ToList();

        FieldDefinitionGrainDto MergeIncomingField(FieldDefinitionGrainDto field) =>
            MergeField(field, existingBySchema);
    }

    public static string? FindDuplicate(IReadOnlyList<FieldDefinitionGrainDto> fields, HashSet<string>? seen = null) =>
        FindDuplicateRecursive(fields, seen ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase));

    private static string? FindDuplicateRecursive(IReadOnlyList<FieldDefinitionGrainDto> fields, HashSet<string> seen)
    {
        return fields
            .Select(FindSeenDuplicate)
            .FirstOrDefault(duplicate => duplicate is not null);

        string? FindSeenDuplicate(FieldDefinitionGrainDto field) => FindDuplicateInField(field, seen);
    }

    private static string GetSchemaName(FieldDefinitionGrainDto field) => field.SchemaName;

    private static string GetGroupKey(IGrouping<string, FieldDefinitionGrainDto> group) => group.Key;

    private static FieldDefinitionGrainDto GetFirstField(IGrouping<string, FieldDefinitionGrainDto> group) => group.First();

    private static string? FindDuplicateInField(FieldDefinitionGrainDto field, HashSet<string> seen)
    {
        if (!seen.Add(field.SchemaName))
        {
            return field.SchemaName;
        }

        return FindDuplicateInNestedFields(field, seen);
    }

    private static string? FindDuplicateInNestedFields(FieldDefinitionGrainDto field, HashSet<string> seen)
    {
        if (field.Fields is not { Length: > 0 })
        {
            return null;
        }

        return FindDuplicateRecursive(field.Fields, seen);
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
    /// Validates field schema name integrity: checks for duplicates and reserved names in one pass.
    /// Also checks for collisions with the entity's own schema name.
    /// Returns a validation error message or <c>null</c> if all names are valid.
    /// </summary>
    public static string? ValidateSchemaNames(IReadOnlyList<FieldDefinitionGrainDto> fields, string? entitySchemaName = null)
    {
        var seen = CreateSeenSchemaNames(entitySchemaName);
        var duplicate = FindDuplicate(fields, seen);
        if (duplicate is not null)
        {
            return FormatDuplicateSchemaNameError(duplicate, entitySchemaName);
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

    private static FieldDefinitionGrainDto MergeField(
        FieldDefinitionGrainDto field,
        Dictionary<string, FieldDefinitionGrainDto> existingBySchema)
    {
        var schemaName = ResolveSchemaName(field, existingBySchema);
        var nestedExisting = GetNestedExisting(schemaName, existingBySchema);

        return field with
        {
            SchemaName = schemaName,
            Fields = field.Fields is { Length: > 0 }
                ? MergeWithExisting(field.Fields, nestedExisting).ToArray()
                : field.Fields
        };
    }

    private static string ResolveSchemaName(
        FieldDefinitionGrainDto field,
        Dictionary<string, FieldDefinitionGrainDto> existingBySchema)
    {
        if (string.IsNullOrWhiteSpace(field.SchemaName))
        {
            return SchemaNameGenerator.Generate(field.DisplayName);
        }

        return ResolveExistingOrNormalizedSchemaName(field.SchemaName, existingBySchema);
    }

    private static string ResolveExistingOrNormalizedSchemaName(
        string schemaName,
        Dictionary<string, FieldDefinitionGrainDto> existingBySchema)
    {
        if (existingBySchema.TryGetValue(schemaName, out var existingField))
        {
            return existingField.SchemaName;
        }

        var normalized = SchemaNameGenerator.Generate(schemaName);
        if (existingBySchema.TryGetValue(normalized, out var existingByNormalized))
        {
            return existingByNormalized.SchemaName;
        }

        return normalized;
    }

    private static FieldDefinitionGrainDto[] GetNestedExisting(
        string schemaName,
        Dictionary<string, FieldDefinitionGrainDto> existingBySchema) =>
        existingBySchema.TryGetValue(schemaName, out var match) && match.Fields is not null
            ? match.Fields
            : [];

    private static HashSet<string> CreateSeenSchemaNames(string? entitySchemaName)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrEmpty(entitySchemaName))
        {
            seen.Add(entitySchemaName);
        }

        return seen;
    }

    private static string FormatDuplicateSchemaNameError(string duplicate, string? entitySchemaName)
    {
        if (duplicate.Equals(entitySchemaName, StringComparison.OrdinalIgnoreCase))
        {
            return $"Field schema name '{duplicate}' collides with entity schema name.";
        }

        return $"Duplicate field schema name '{duplicate}'.";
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

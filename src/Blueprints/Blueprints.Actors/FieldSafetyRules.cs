namespace Dilcore.Blueprints.Actors;

/// <summary>Rules that keep data stored under a field correct: a fixed type and a name used only once.</summary>
internal static class FieldSafetyRules
{
    public static FieldError? FindChangedType(
        IReadOnlyList<FieldDefinitionGrainDto> incoming,
        IReadOnlyList<FieldDefinitionGrainDto> existing)
    {
        var saved = FieldPaths.Walk(existing).ToLookup(PathOf, TypeOf, StringComparer.OrdinalIgnoreCase);

        return FieldPaths.Walk(incoming)
            .Select(DescribeChange)
            .FirstOrDefault(error => error is not null);

        FieldError? DescribeChange(FieldEntry entry) => DescribeChangedType(entry, saved[entry.Path].FirstOrDefault());
    }

    public static FieldError? FindRetiredName(
        IReadOnlyList<FieldDefinitionGrainDto> incoming,
        IReadOnlyCollection<string> retiredPaths)
    {
        var retired = new HashSet<string>(retiredPaths, StringComparer.OrdinalIgnoreCase);
        var reused = FieldPaths.Walk(incoming).FirstOrDefault(IsRetired);

        return reused is null
            ? null
            : new FieldError(
                reused.Location,
                $"Field schema name '{reused.Path}' was used by a removed field and cannot be used again.");

        bool IsRetired(FieldEntry entry) => retired.Contains(entry.Path);
    }

    /// <summary>The retired paths after the fields change.</summary>
    public static List<string> Retire(
        IReadOnlyList<FieldDefinitionGrainDto> oldFields,
        IReadOnlyList<FieldDefinitionGrainDto> newFields,
        IReadOnlyCollection<string> retiredPaths)
    {
        var removed = FieldPaths.Walk(oldFields).Select(PathOf)
            .Except(FieldPaths.Walk(newFields).Select(PathOf), StringComparer.OrdinalIgnoreCase);

        return retiredPaths.Union(removed, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static FieldError? DescribeChangedType(FieldEntry entry, string? savedType)
    {
        var incomingType = entry.Field.Type;
        var keepsType = savedType is null || savedType.Equals(incomingType, StringComparison.OrdinalIgnoreCase);
        return keepsType
            ? null
            : new FieldError(
                entry.Location,
                $"Field '{entry.Path}' is a {savedType} and cannot become a {incomingType}. Remove the field and add a new one.");
    }

    private static string PathOf(FieldEntry entry) => entry.Path;

    private static string TypeOf(FieldEntry entry) => entry.Field.Type;
}
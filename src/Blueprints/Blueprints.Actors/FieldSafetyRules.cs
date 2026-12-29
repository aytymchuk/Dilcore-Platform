namespace Dilcore.Blueprints.Actors;

/// <summary>Rules that keep data stored under a field correct: a fixed type and a name used only once.</summary>
internal static class FieldSafetyRules
{
    public static string? FindChangedType(
        IReadOnlyList<FieldDefinitionGrainDto> incoming,
        IReadOnlyList<FieldDefinitionGrainDto> existing)
    {
        var saved = FieldPaths.Walk(existing).ToLookup(PathOf, TypeOf, StringComparer.OrdinalIgnoreCase);

        return FieldPaths.Walk(incoming)
            .Select(DescribeChange)
            .FirstOrDefault(error => error is not null);

        string? DescribeChange((string Path, FieldDefinitionGrainDto Field) entry) =>
            DescribeChangedType(entry.Path, saved[entry.Path].FirstOrDefault(), entry.Field.Type);
    }

    public static string? FindRetiredName(
        IReadOnlyList<FieldDefinitionGrainDto> incoming,
        IReadOnlyCollection<string> retiredPaths)
    {
        var retired = new HashSet<string>(retiredPaths, StringComparer.OrdinalIgnoreCase);
        var reused = FieldPaths.Walk(incoming).Select(PathOf).FirstOrDefault(retired.Contains);

        return reused is null
            ? null
            : $"Field schema name '{reused}' was used by a removed field and cannot be used again.";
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

    private static string? DescribeChangedType(string path, string? savedType, string incomingType)
    {
        var keepsType = savedType is null || savedType.Equals(incomingType, StringComparison.OrdinalIgnoreCase);
        return keepsType
            ? null
            : $"Field '{path}' is a {savedType} and cannot become a {incomingType}. Remove the field and add a new one.";
    }

    private static string PathOf((string Path, FieldDefinitionGrainDto Field) entry) => entry.Path;

    private static string TypeOf((string Path, FieldDefinitionGrainDto Field) entry) => entry.Field.Type;
}
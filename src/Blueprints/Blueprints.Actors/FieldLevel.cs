using System.Globalization;
using Dilcore.Blueprints.Domain;

namespace Dilcore.Blueprints.Actors;

/// <summary>The saved fields next to each other, with the path that leads to them.</summary>
internal record FieldLevel(
    IReadOnlyList<FieldDefinitionGrainDto> Existing,
    IReadOnlyCollection<string> RetiredPaths,
    string Prefix,
    IReadOnlyList<TakenFieldName> Taken)
{
    private const int FirstSuffix = 2;

    public static FieldLevel Root(
        IReadOnlyList<FieldDefinitionGrainDto> existing,
        IReadOnlyCollection<string> retiredPaths,
        IReadOnlyList<TakenFieldName> taken) =>
        new(existing, retiredPaths, string.Empty, taken);

    public FieldDefinitionGrainDto? Find(string schemaName)
    {
        return Existing.FirstOrDefault(IsNamed);

        bool IsNamed(FieldDefinitionGrainDto field) =>
            field.SchemaName.Equals(schemaName, StringComparison.OrdinalIgnoreCase);
    }

    public FieldLevel Below(string schemaName) =>
        this with
        {
            Existing = Find(schemaName)?.Fields ?? [],
            Prefix = FieldPaths.Join(Prefix, schemaName),
            Taken = []
        };

    public bool IsRetired(string schemaName) =>
        RetiredPaths.Contains(FieldPaths.Join(Prefix, schemaName), StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The schema name for a field sent without one: the saved field it stands for, or else the name itself,
    /// with the next free number when a removed field had it, or a relationship has or had it.
    /// </summary>
    public string Suggest(string schemaName, string displayName)
    {
        if (Find(schemaName) is { } saved)
        {
            return saved.SchemaName;
        }

        var isUnavailable = IsRetired(schemaName) || IsRelationshipName(schemaName);
        return isUnavailable ? Number(schemaName, displayName, FirstSuffix) : schemaName;
    }

    private bool IsRelationshipName(string schemaName) =>
        Taken.FindBySchemaName(schemaName) is { IsRelationship: true };

    // A numbered field with the same display name is this field, saved under its number earlier.
    private string Number(string schemaName, string displayName, int suffix)
    {
        var number = suffix.ToString(CultureInfo.InvariantCulture);
        var room = EntityDefinitionLimits.SchemaNameMaxLength - number.Length;
        var candidate = $"{schemaName[..Math.Min(schemaName.Length, room)]}{number}";
        var saved = Find(candidate);
        if (string.Equals(saved?.DisplayName, displayName, StringComparison.OrdinalIgnoreCase))
        {
            return saved!.SchemaName;
        }

        var isUnused = saved is null && IsRetired(candidate) == false;
        var isFree = isUnused && Taken.FindBySchemaName(candidate) is null;
        return isFree ? candidate : Number(schemaName, displayName, suffix + 1);
    }
}
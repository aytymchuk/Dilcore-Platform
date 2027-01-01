namespace Dilcore.Blueprints.Actors;

/// <summary>The top-level schema names that an entity's own fields and relationship sides use, removed ones too.</summary>
internal static class OwnSchemaNames
{
    public static TakenFieldName[] OfFields(
        string owner, IReadOnlyList<FieldDefinitionGrainDto> fields, IReadOnlyCollection<string> retiredPaths)
    {
        var retired = retiredPaths.Where(IsTopLevel);
        return Of(owner, fields.Select(NameOfField).ToArray(), retired, isRelationship: false);

        static bool IsTopLevel(string path) => path.Contains('.') == false;
    }

    public static TakenFieldName[] OfRelationships(
        string owner, IReadOnlyList<EntityReferenceGrainDto> references, IReadOnlyCollection<string> retiredNames) =>
        Of(owner, references.Select(NameOfSide).ToArray(), retiredNames, isRelationship: true);

    private static TakenFieldName[] Of(
        string owner, IReadOnlyList<string> active, IEnumerable<string> retired, bool isRelationship)
    {
        var removed = retired.Except(active, StringComparer.OrdinalIgnoreCase);
        return active.Select(ToActive).Concat(removed.Select(ToRetired)).ToArray();

        TakenFieldName ToActive(string name) => new()
        {
            SchemaName = name,
            OwnerDisplayName = owner,
            IsRelationship = isRelationship
        };
        TakenFieldName ToRetired(string name) => new()
        {
            SchemaName = name,
            OwnerDisplayName = owner,
            IsRelationship = isRelationship,
            IsRetired = true
        };
    }

    private static string NameOfField(FieldDefinitionGrainDto field) => field.SchemaName;

    private static string NameOfSide(EntityReferenceGrainDto side) => side.SchemaName;
}
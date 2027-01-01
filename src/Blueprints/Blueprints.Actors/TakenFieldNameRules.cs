namespace Dilcore.Blueprints.Actors;

/// <summary>Refuses a new top-level field with a name that a relationship, or a field along the chain, has.</summary>
internal static class TakenFieldNameRules
{
    private const string SchemaNameProperty = "schemaName";

    /// <summary>The first added field with a taken name. A field the entity already has stays.</summary>
    public static FieldError? FindTaken(
        IReadOnlyList<FieldDefinitionGrainDto> fields,
        IReadOnlyList<FieldDefinitionGrainDto> saved,
        IReadOnlyList<TakenFieldName> taken)
    {
        var kept = saved.Select(NameOf).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return fields.Select(FindAt).FirstOrDefault(error => error is not null);

        FieldError? FindAt(FieldDefinitionGrainDto field, int index)
        {
            var isKept = kept.Contains(field.SchemaName);
            return isKept ? null : Find(field.SchemaName, index, taken);
        }
    }

    private static FieldError? Find(string schemaName, int index, IReadOnlyList<TakenFieldName> taken)
    {
        var holder = taken.FindBySchemaName(schemaName);
        if (holder is null)
        {
            return null;
        }

        var path = $"{FieldLocation.At(string.Empty, index)}.{SchemaNameProperty}";
        return new FieldError(path, holder.Describe(ReferenceChainRefusals.ThisEntity));
    }

    private static string NameOf(FieldDefinitionGrainDto field) => field.SchemaName;
}
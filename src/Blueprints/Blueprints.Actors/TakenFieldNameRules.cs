namespace Dilcore.Blueprints.Actors;

/// <summary>Refuses a new top-level field with a name that a base, or a derived entity, has.</summary>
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
        var holder = taken.FirstOrDefault(IsSame);
        if (holder is null)
        {
            return null;
        }

        var path = $"{FieldLocation.At(string.Empty, index)}.{SchemaNameProperty}";
        return new FieldError(path, Describe(holder));

        bool IsSame(TakenFieldName name) => name.SchemaName.Equals(schemaName, StringComparison.OrdinalIgnoreCase);
    }

    private static string Describe(TakenFieldName holder)
    {
        var relation = holder.IsOwnerDerived ? ", which is based on this entity," : string.Empty;
        var verb = holder.IsRetired ? "already used and removed" : "already has";
        return $"\"{holder.OwnerDisplayName}\"{relation} {verb} a field with the schema name \"{holder.SchemaName}\".";
    }

    private static string NameOf(FieldDefinitionGrainDto field) => field.SchemaName;
}
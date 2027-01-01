namespace Dilcore.Blueprints.Actors;

internal static class TakenSchemaNameExtensions
{
    public static TakenFieldName? FindBySchemaName(this IEnumerable<TakenFieldName> taken, string schemaName)
    {
        return taken.FirstOrDefault(IsSame);

        bool IsSame(TakenFieldName name) => name.SchemaName.Equals(schemaName, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Says who has the name, for a holder that is based on <paramref name="subject"/> or not.</summary>
    public static string Describe(this TakenFieldName holder, string subject)
    {
        var relation = holder.IsOwnerDerived ? $", which is based on {subject}," : string.Empty;
        var verb = holder.IsRetired ? "already used and removed" : "already has";
        var kind = holder.IsRelationship ? "relationship" : "field";
        return $"\"{holder.OwnerDisplayName}\"{relation} {verb} a {kind} with the schema name \"{holder.SchemaName}\".";
    }
}
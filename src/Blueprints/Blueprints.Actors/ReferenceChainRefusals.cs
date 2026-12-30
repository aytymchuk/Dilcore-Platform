namespace Dilcore.Blueprints.Actors;

/// <summary>Refuses a name that a side of a base, or of a derived entity, has.</summary>
internal static class ReferenceChainRefusals
{
    public const string ThisEntity = "this entity";

    public static EntityDefinitionGrainResult Name(TakenReferenceName holder, string subject)
    {
        var message = $"{Holder(holder, subject)} already has a relationship called \"{holder.Name?.Trim()}\".";
        return EntityDefinitionGrainResult.NameTaken(message) with { NamesHolder = true };
    }

    public static EntityDefinitionGrainResult SchemaName(TakenReferenceName holder, string subject)
    {
        var message =
            $"{Holder(holder, subject)} already has a relationship with the schema name \"{holder.SchemaName}\".";
        return EntityDefinitionGrainResult.SchemaNameTaken(message) with { NamesHolder = true };
    }

    private static string Holder(TakenReferenceName holder, string subject)
    {
        var relation = holder.IsOwnerDerived ? $", which is based on {subject}," : string.Empty;
        return $"\"{holder.OwnerDisplayName}\"{relation}";
    }
}
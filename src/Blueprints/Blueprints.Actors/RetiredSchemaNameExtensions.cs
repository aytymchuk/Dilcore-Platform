namespace Dilcore.Blueprints.Actors;

internal static class RetiredSchemaNameExtensions
{
    public static bool IsRetired(this EntityDefinitionState state, string referenceSchemaName) =>
        state.RetiredReferenceSchemaNames.Contains(referenceSchemaName, StringComparer.OrdinalIgnoreCase);

    public static bool IsTaken(this EntityDefinitionState state, string referenceSchemaName) =>
        state.References.ContainsSchemaName(referenceSchemaName) || state.IsRetired(referenceSchemaName);

    public static void Retire(this EntityDefinitionState state, string referenceSchemaName)
    {
        if (state.IsRetired(referenceSchemaName))
        {
            return;
        }

        state.RetiredReferenceSchemaNames.Add(referenceSchemaName);
    }

    public static void Free(this EntityDefinitionState state, string referenceSchemaName)
    {
        state.RetiredReferenceSchemaNames.RemoveAll(Matches);

        bool Matches(string existing) =>
            string.Equals(existing, referenceSchemaName, StringComparison.OrdinalIgnoreCase);
    }
}
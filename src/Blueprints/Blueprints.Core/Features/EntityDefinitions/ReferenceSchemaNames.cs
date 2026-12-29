using Dilcore.Blueprints.Domain;

namespace Dilcore.Blueprints.Core.Features.EntityDefinitions;

internal static class ReferenceSchemaNames
{
    public static string Normalize(string? schemaName)
    {
        if (string.IsNullOrWhiteSpace(schemaName))
        {
            return schemaName ?? string.Empty;
        }

        return SchemaNameGenerator.SafeResolve(schemaName, schemaName).ValueOrDefault ?? schemaName;
    }
}
using Dilcore.Blueprints.Domain;

namespace Dilcore.Blueprints.Actors;

public static class EntityReferenceSchemaNameExtensions
{
    public static string GenerateReferenceSchemaName(string sourceEntitySchemaName, string targetEntitySchemaName)
    {
        if (string.IsNullOrWhiteSpace(sourceEntitySchemaName))
        {
            return CompactSchemaName(targetEntitySchemaName);
        }

        if (string.IsNullOrWhiteSpace(targetEntitySchemaName))
        {
            return CompactSchemaName(sourceEntitySchemaName);
        }

        var combined = CombineReferenceSchemaName(sourceEntitySchemaName, targetEntitySchemaName);
        return SchemaNameGenerator.Resolve(combined, combined);
    }

    public static string CompactSchemaName(string schemaName)
    {
        if (string.IsNullOrWhiteSpace(schemaName))
        {
            return "relation";
        }

        var compact = StripSchemaNameDigits(schemaName);
        compact = FallbackIfBlank(compact);
        return TruncateSchemaName(compact);
    }

    private static string CombineReferenceSchemaName(string sourceEntitySchemaName, string targetEntitySchemaName)
    {
        var sourceBase = CompactSchemaName(sourceEntitySchemaName);
        var targetBase = CompactSchemaName(targetEntitySchemaName);
        var targetEntityPascalCase = char.ToUpperInvariant(targetBase[0]) + targetBase[1..];
        var combined = $"{sourceBase}{targetEntityPascalCase}";

        if (combined.Length <= EntityDefinitionLimits.SchemaNameMaxLength)
        {
            return combined;
        }

        return TruncateCombinedSchemaName(sourceBase, targetEntityPascalCase);
    }

    private static string TruncateCombinedSchemaName(string sourceBase, string targetEntityPascalCase)
    {
        var maxSourceLength = Math.Max(1, EntityDefinitionLimits.SchemaNameMaxLength / 2);
        var truncatedSource = sourceBase[..Math.Min(sourceBase.Length, maxSourceLength)];
        var remainingForTarget = EntityDefinitionLimits.SchemaNameMaxLength - truncatedSource.Length;
        var truncatedTarget = targetEntityPascalCase[..Math.Min(targetEntityPascalCase.Length, remainingForTarget)];
        return $"{truncatedSource}{truncatedTarget}";
    }

    private static string StripSchemaNameDigits(string schemaName)
    {
        var firstDigitIndex = schemaName.IndexOfAny("0123456789".ToCharArray());
        return firstDigitIndex > 0 ? schemaName[..firstDigitIndex] : schemaName;
    }

    private static string FallbackIfBlank(string compact)
    {
        if (string.IsNullOrWhiteSpace(compact))
        {
            return "relation";
        }

        return compact;
    }

    private static string TruncateSchemaName(string compact)
    {
        if (compact.Length > EntityDefinitionLimits.SchemaNameMaxLength)
        {
            return compact[..EntityDefinitionLimits.SchemaNameMaxLength];
        }

        return compact;
    }
}

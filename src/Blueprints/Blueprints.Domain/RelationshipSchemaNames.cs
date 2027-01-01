using System.Globalization;
using Dilcore.Blueprints.Domain.Entities;

namespace Dilcore.Blueprints.Domain;

/// <summary>
/// The schema name of a relationship side ends with <c>Id</c> for one related record and <c>Ids</c> for many.
/// The React app repeats these rules for its preview.
/// </summary>
public static class RelationshipSchemaNames
{
    private const string OneSuffix = "Id";
    private const string ManySuffix = "Ids";

    /// <summary>The name with the suffix of the type, which replaces the other one.</summary>
    public static string WithSuffix(string name, EntityReferenceType type) =>
        Compose(Stem(name), string.Empty, SuffixOf(type));

    /// <summary>A suffixed name with a number before the suffix.</summary>
    public static string Numbered(string name, int number, EntityReferenceType type) =>
        Compose(Stem(name), number.ToString(CultureInfo.InvariantCulture), SuffixOf(type));

    private static string SuffixOf(EntityReferenceType type) =>
        type == EntityReferenceType.OneToMany ? ManySuffix : OneSuffix;

    private static string Stem(string name)
    {
        if (EndsWith(name, ManySuffix))
        {
            return name[..^ManySuffix.Length];
        }

        return EndsWith(name, OneSuffix) ? name[..^OneSuffix.Length] : name;
    }

    private static bool EndsWith(string name, string suffix) =>
        name.Length > suffix.Length && name.EndsWith(suffix, StringComparison.Ordinal);

    private static string Compose(string stem, string number, string suffix)
    {
        var room = EntityDefinitionLimits.SchemaNameMaxLength - number.Length - suffix.Length;
        return $"{stem[..Math.Min(stem.Length, room)]}{number}{suffix}";
    }
}
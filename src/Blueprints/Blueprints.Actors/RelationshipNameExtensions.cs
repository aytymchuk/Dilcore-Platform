using System.Globalization;
using Dilcore.Blueprints.Domain;

namespace Dilcore.Blueprints.Actors;

/// <summary>A relationship name is used once within an entity, ignoring case and surrounding spaces.</summary>
internal static class RelationshipNameExtensions
{
    public static bool IsSameName(string? first, string? second) =>
        string.Equals(first?.Trim(), second?.Trim(), StringComparison.OrdinalIgnoreCase);

    public static int CountNamed(this IEnumerable<EntityReferenceGrainDto> sides, string? name)
    {
        return sides.Count(IsNamed);

        bool IsNamed(EntityReferenceGrainDto side) => IsSameName(side.Name, name);
    }

    /// <summary>The suggested name, with the first number that makes it free.</summary>
    public static string FindFreeName(this IReadOnlyCollection<EntityReferenceGrainDto> sides, string suggested)
    {
        var name = suggested;
        for (var number = 2; sides.CountNamed(name) > 0; number++)
        {
            name = Numbered(suggested, number);
        }

        return name;
    }

    private static string Numbered(string name, int number)
    {
        var suffix = string.Create(CultureInfo.InvariantCulture, $" {number}");
        var room = EntityDefinitionLimits.DisplayNameMaxLength - suffix.Length;

        return $"{name[..Math.Min(name.Length, room)]}{suffix}";
    }
}
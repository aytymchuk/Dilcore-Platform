using System.Text.RegularExpressions;

namespace Dilcore.Tenancy.Actors;

/// <summary>
/// Builds a tenant storage identifier from up to four alphanumeric characters of the display name
/// and the last 12 hexadecimal characters of the tenant id.
/// </summary>
public static partial class StorageIdentifierGenerator
{
    public const int MaxPrefixLength = 4;
    public const int IdSuffixLength = 12;

    public static string Generate(string displayName, Guid id)
    {
        var cleansed = NonAlphanumericRegex().Replace(displayName, "").ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(cleansed))
        {
            throw new ArgumentException("Tenant display name must contain at least one alphanumeric character.", nameof(displayName));
        }

        var prefix = cleansed.Length >= MaxPrefixLength ? cleansed[..MaxPrefixLength] : cleansed;
        var suffix = id.ToString("N")[^IdSuffixLength..];
        return $"{prefix}-{suffix}";
    }

    [GeneratedRegex("[^a-zA-Z0-9]")]
    private static partial Regex NonAlphanumericRegex();
}
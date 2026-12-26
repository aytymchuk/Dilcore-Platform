using System.Text.Json.Serialization;

namespace Dilcore.Extensions.Scalar;

public sealed class ScalarAuthenticationSettings
{
    public string? ClientId { get; set; }

    /// <summary>
    /// The OAuth2 client secret. This property is excluded from serialization to prevent accidental logging or exposure.
    /// </summary>
    [JsonIgnore]
    public string? ClientSecret { get; set; }

    public string? Audience { get; set; }
    public string? PreferredSecurityScheme { get; set; }

    public HashSet<string> Scopes { get; set; } = [];
}

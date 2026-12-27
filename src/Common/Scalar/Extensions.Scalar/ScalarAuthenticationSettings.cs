namespace Dilcore.Extensions.Scalar;

public sealed class ScalarAuthenticationSettings
{
    public string? ClientId { get; set; }

    public string? Audience { get; set; }

    public string? PreferredSecurityScheme { get; set; }

    public HashSet<string> Scopes { get; set; } = [];
}
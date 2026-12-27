namespace Dilcore.WebApp.Bff.Settings;

public class ClerkClientSettings
{
    public const string SectionName = "AuthenticationSettings:Clerk";

    public string Authority { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>
    /// The BFF has a client of its own. The authority and audience are shared with the API,
    /// so they alone do not turn sign-in on.
    /// </summary>
    public bool HasClient => !string.IsNullOrWhiteSpace(ClientId) || !string.IsNullOrWhiteSpace(ClientSecret);

    public bool LacksClient => !HasClient;
}
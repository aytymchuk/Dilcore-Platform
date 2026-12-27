namespace Dilcore.Authentication.Http.Extensions;

public class ClerkSettings
{
    public string Authority { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string? DocsClientId { get; set; }
}
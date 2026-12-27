namespace Dilcore.Extensions.OpenApi.Abstractions;

public sealed class OpenApiAuthenticationSettings
{
    public string? AuthorizationUrl { get; set; }

    public string? TokenUrl { get; set; }
}
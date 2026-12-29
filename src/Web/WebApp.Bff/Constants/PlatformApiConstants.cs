namespace Dilcore.WebApp.Bff.Constants;

internal static class PlatformApiConstants
{
    /// <summary>The client that wakes the API. The operations have their own, typed clients.</summary>
    public const string WarmUpClientName = "platform-api";

    public const string BearerScheme = "Bearer";
    public const string TenantHeader = "x-tenant";

    /// <summary>Longer than a cold start of the API, and shorter than the 240 seconds of the ingress.</summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(120);

    public static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(15);

    public const string RetryPipelineName = "transient-failures";

    /// <summary>Few and quick, because the React app retries on top of these.</summary>
    public const int RetryAttempts = 2;

    public static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(200);
}
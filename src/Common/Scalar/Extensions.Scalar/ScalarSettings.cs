namespace Dilcore.Extensions.Scalar;

public sealed class ScalarSettings
{
    public string Title { get; set; } = ScalarConstants.DefaultTitle;
    public string Version { get; set; } = ScalarConstants.DefaultVersion;
    public ScalarTheme Theme { get; set; } = ScalarTheme.DeepSpace;
    public string Endpoint { get; set; } = ScalarConstants.Endpoint;
    public ScalarAuthenticationSettings? Authentication { get; set; }
}

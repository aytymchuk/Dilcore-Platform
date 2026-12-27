namespace Dilcore.WebApp.Bff.Constants;

internal static class RouteConstants
{
    public const string Health = "/health";
    public const string CatchAll = "/{**path}";
    public const string Api = "/api/{**path}";
    public const string Bff = "/bff/{**path}";
    public const string Assets = "/assets";
    public const string IndexFile = "index.html";
}
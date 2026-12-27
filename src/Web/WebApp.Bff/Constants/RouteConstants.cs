namespace Dilcore.WebApp.Bff.Constants;

internal static class RouteConstants
{
    public const string Health = "/health";
    public const string CatchAll = "/{**path}";
    public const string Api = "/api/{**path}";
    public const string Bff = "/bff/{**path}";
    public const string Login = "/bff/login";
    public const string Logout = "/bff/logout";
    public const string Session = "/bff/session";
    public const string Home = "/";
    public const string LoginFailed = "/login-failed";
    public const string Assets = "/assets";
    public const string IndexFile = "index.html";
}
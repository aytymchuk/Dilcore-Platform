using Dilcore.Authentication.Http.Extensions;

namespace Dilcore.WebApi.Settings;

public class AuthenticationSettings
{
    public ClerkSettings? Clerk { get; set; }
    public string[] Scopes { get; set; } = ["openid", "profile", "email"];
}
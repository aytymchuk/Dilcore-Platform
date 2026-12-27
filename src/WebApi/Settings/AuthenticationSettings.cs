using Dilcore.Authentication.Auth0;
using Dilcore.Authentication.Http.Extensions;

namespace Dilcore.WebApi.Settings;

public class AuthenticationSettings
{
    public Auth0Settings? Auth0 { get; set; }
    public ClerkSettings? Clerk { get; set; }
    public string[] Scopes { get; set; } = ["openid", "profile", "email"];
}
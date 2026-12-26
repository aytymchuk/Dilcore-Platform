namespace Dilcore.WebApp.Tests.Extensions;

internal class FakeNavigationManager : Microsoft.AspNetCore.Components.NavigationManager
{
    public FakeNavigationManager()
    {
        Initialize("http://localhost/", "http://localhost/");
    }
}

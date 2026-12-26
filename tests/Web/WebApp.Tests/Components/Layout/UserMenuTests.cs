using Bunit;
using Bunit.TestDoubles;
using Dilcore.WebApp.Components.Layout;
using Dilcore.WebApp.Features.Users;
using Dilcore.WebApp.Models.Users;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace Dilcore.WebApp.Tests.Components.Layout;

[TestFixture]
public class UserMenuTests
{
    private BunitContext _ctx = default!;
    private BunitAuthorizationContext _authContext = default!;
    private IRenderedComponent<MudPopoverProvider> _popoverProvider = default!;

    [SetUp]
    public void Setup()
    {
        _ctx = new BunitContext();
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.Services.AddMudServices();
        RegisterDevelopmentEnvironment();
        _authContext = _ctx.AddAuthorization();
        _popoverProvider = _ctx.Render<MudPopoverProvider>();
    }

    [TearDown]
    public async Task TearDownAsync()
    {
        _popoverProvider?.Dispose();
        if (_ctx is not null)
        {
            await _ctx.DisposeAsync();
        }
    }

    [Test]
    public void DisplaysAvatar_WhenAuthenticated_WithUserState()
    {
        // Arrange
        _authContext.SetAuthorized("Test User");
        var userState = CreateUserStateProvider(
            new UserModel(Guid.NewGuid(), "test@example.com", "Test", "User"));

        // Act
        var cut = RenderWithCascadingUserState(userState);

        // Assert
        AssertAuthenticatedAvatar(cut);
    }

    [Test]
    public void DisplaysAvatarWithFallbackInitial_WhenAuthenticated_WithoutCurrentUser()
    {
        // Arrange
        _authContext.SetAuthorized("Test User");

        // Act
        var userState = CreateUserStateProvider(currentUser: null);
        var cut = RenderWithCascadingUserState(userState);

        // Assert
        AssertAuthenticatedAvatar(cut);
    }

    [Test]
    public void DisplaysSignInButton_WhenNotAuthenticated()
    {
        // Arrange
        _authContext.SetNotAuthorized();

        // Act
        var cut = RenderWithCascadingUserState(CreateUserStateProvider(currentUser: null));

        // Assert
        cut.Markup.ShouldContain("Sign In");
        cut.FindAll(".mud-avatar").Count.ShouldBe(0);
    }

    [Test]
    public void RendersMenuComponent_WhenAuthenticated()
    {
        // Arrange
        _authContext.SetAuthorized("Test User");
        var userState = CreateUserStateProvider(
            new UserModel(Guid.NewGuid(), "test@example.com", "Test", "User"));

        // Act
        var cut = RenderWithCascadingUserState(userState);

        // Assert
        cut.FindAll(".mud-menu").Count.ShouldBe(1);
    }

    [Test]
    public void DisplaysUserDetails_WhenMenuIsOpened()
    {
        // Act
        var testUser = new UserModel(Guid.NewGuid(), "test@example.com", "Test", "User");
        _authContext.SetAuthorized("Test User");
        var cut = RenderWithCascadingUserState(CreateUserStateProvider(testUser));
        OpenUserMenu(cut);

        // Assert
        AssertUserDetailsInPopover(testUser);
    }

    private void RegisterDevelopmentEnvironment()
    {
        var mockEnv = new Mock<IWebHostEnvironment>();
        mockEnv.Setup(e => e.EnvironmentName).Returns("Development");
        _ctx.Services.AddSingleton(mockEnv.Object);
    }

    private IRenderedComponent<UserMenu> RenderWithCascadingUserState(UserStateProvider userState)
    {
        return _ctx.Render<UserMenu>(AddUserState);

        void AddUserState(ComponentParameterCollectionBuilder<UserMenu> parameters)
        {
            parameters.Add(p => p.UserState, userState);
        }
    }

    private static UserStateProvider CreateUserStateProvider(UserModel? currentUser)
    {
        var provider = new UserStateProvider();

        if (currentUser is null)
        {
            return provider;
        }

        provider.CurrentUser = currentUser;

        return provider;
    }

    private static void AssertAuthenticatedAvatar(IRenderedComponent<UserMenu> cut)
    {
        cut.FindAll(".mud-avatar").Count.ShouldBeGreaterThan(0);
        cut.Markup.ShouldNotContain("Sign In");
    }

    private static void OpenUserMenu(IRenderedComponent<UserMenu> cut)
    {
        cut.Find(".mud-menu-activator").Click();
    }

    private void AssertUserDetailsInPopover(UserModel testUser)
    {
        _popoverProvider.WaitForAssertion(HasPopoverTypography);

        var nameElement = _popoverProvider.Find(".mud-typography.font-bold");
        nameElement.TextContent.Trim().ShouldBe(testUser.FullName);

        var emailElement = _popoverProvider.Find(".mud-typography-caption");
        emailElement.TextContent.Trim().ShouldBe(testUser.Email);
    }

    private void HasPopoverTypography()
    {
        _popoverProvider.FindAll(".mud-typography").Count.ShouldBeGreaterThan(0);
    }
}
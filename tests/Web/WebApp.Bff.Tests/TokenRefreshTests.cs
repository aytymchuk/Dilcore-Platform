namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class TokenRefreshTests : SignInTestBase
{
    private static readonly TimeSpan PastAccessTokenLifetime = TimeSpan.FromHours(2);

    [SetUp]
    public async Task SignInAsync()
    {
        using var response = await Host.SignInAsync();
    }

    [Test]
    public async Task GetSession_WithValidAccessToken_DoesNotRefresh()
    {
        // Act
        using var response = await Host.GetSessionAsync();

        // Assert
        Host.Clerk.TokenRequests.Count.ShouldBe(1);
    }

    [Test]
    public async Task GetSession_ParallelAfterExpiry_RefreshesOnce()
    {
        // Arrange
        Host.Time.Advance(PastAccessTokenLifetime);
        Host.Clerk.RefreshDelay = TimeSpan.FromMilliseconds(200);

        // Act
        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(GetSessionAsync));
        using var later = await Host.GetSessionAsync();

        // Assert
        responses.Append(later).ShouldAllBe(response => response.StatusCode == HttpStatusCode.OK);
        var refresh = Host.Clerk.TokenRequests.Where(IsRefresh).ShouldHaveSingleItem();
        refresh["refresh_token"].ShouldBe("refresh-token-1");
        refresh["resource"].ShouldBe(ClerkTestSettings.Audience);
        refresh["client_secret"].ShouldBe(ClerkTestSettings.ClientSecret);
    }

    [Test]
    public async Task GetSession_WhenRefreshFails_EndsTheSession()
    {
        // Arrange
        Host.Time.Advance(PastAccessTokenLifetime);
        Host.Clerk.FailRefresh = true;

        // Act
        using var first = await Host.GetSessionAsync();
        using var second = await Host.GetSessionAsync();

        // Assert
        first.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        second.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        Host.Cache.Entries.ShouldBeEmpty();
        Host.Clerk.TokenRequests.Count(IsRefresh).ShouldBe(1);
    }

    [Test]
    public async Task GetSession_AfterSevenDays_RequiresSignIn()
    {
        // Arrange
        Host.Time.Advance(TimeSpan.FromDays(7) + TimeSpan.FromMinutes(1));

        // Act
        using var response = await Host.GetSessionAsync();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static bool IsRefresh(Dictionary<string, string> form) => form["grant_type"] == "refresh_token";

    private Task<HttpResponseMessage> GetSessionAsync(int request) => Host.GetSessionAsync();
}
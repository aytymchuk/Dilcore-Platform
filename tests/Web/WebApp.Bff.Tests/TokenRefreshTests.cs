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

    [TestCase(false)]
    [TestCase(true)]
    public async Task SignInAgain_WhileRefreshIsPending_KeepsTheNewSession(bool refreshFails)
    {
        // Arrange
        var (login, pending, gate) = await HoldRefreshDuringLoginAsync(refreshFails);

        // Act
        await ReturnFromClerkDuringAsync(login, gate);
        using var refreshed = await pending;

        // Assert
        var refreshToken = await NextRefreshTokenAsync();
        refreshToken.ShouldBe("refresh-token-2");
    }

    // The refresh token the session holds shows which sign-in it belongs to.
    private async Task<string> NextRefreshTokenAsync()
    {
        Host.Clerk.RefreshGate = null;
        Host.Clerk.FailRefresh = false;
        Host.Time.Advance(PastAccessTokenLifetime);
        using var response = await Host.GetSessionAsync();
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        return Host.Clerk.TokenRequests.Last(IsRefresh)["refresh_token"];
    }

    // The user is already at Clerk when the access token expires and a request starts refreshing it.
    private async Task<(Dictionary<string, string>, Task<HttpResponseMessage>, TestGate)> HoldRefreshDuringLoginAsync(
        bool refreshFails)
    {
        Host.Time.Advance(TimeSpan.FromMinutes(55));
        var login = await Host.StartLoginAsync();
        Host.Time.Advance(TimeSpan.FromMinutes(5));

        var gate = new TestGate();
        Host.Clerk.RefreshGate = gate;
        Host.Clerk.FailRefresh = refreshFails;
        var pending = Host.GetSessionAsync();
        await gate.Arrived;

        return (login, pending, gate);
    }

    // The sign-in gets its tokens first. It may then wait for the refresh, so the gate opens while it runs.
    private async Task ReturnFromClerkDuringAsync(Dictionary<string, string> login, TestGate gate)
    {
        var exchange = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Host.Clerk.CodeExchange = exchange;
        var signIn = Host.ReturnFromClerkAsync(login);
        await exchange.Task.WaitAsync(TimeSpan.FromSeconds(10));
        using var wait = new CancellationTokenSource();
        await Task.WhenAny(signIn, Task.Delay(TimeSpan.FromMilliseconds(500), wait.Token));
        await wait.CancelAsync();
        gate.Open();
        using var response = await signIn;
    }

    private static bool IsRefresh(Dictionary<string, string> form) => form["grant_type"] == "refresh_token";

    private Task<HttpResponseMessage> GetSessionAsync(int request) => Host.GetSessionAsync();
}
using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>Asking for the session, the app's first call, starts the API before it is needed.</summary>
[TestFixture]
public class ApiWarmUpTests : ApiProxyTestBase
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly TaskCompletionSource<HttpContext> _ping = new(TaskCreationOptions.RunContinuationsAsynchronously);

    [Test]
    public async Task GetSession_WhenTheApiIsConfigured_WakesItWithoutUserCredentials()
    {
        // Arrange
        Api.Respond = ReceiveAsync;

        // Act
        using var response = await Host.GetSessionAsync();
        await _ping.Task.WaitAsync(Patience);

        // Assert
        var request = Api.Requests.ShouldHaveSingleItem();
        request.Path.ShouldBe("/");
        request.Headers.ContainsKey("Authorization").ShouldBeFalse();
        request.Headers.ContainsKey("Cookie").ShouldBeFalse();
    }

    [Test]
    public async Task GetSession_WhileTheApiIsStillStarting_DoesNotWaitForIt()
    {
        // Arrange
        Api.Respond = StayingSilentAsync;

        // Act
        using var response = await Host.GetSessionAsync().WaitAsync(Patience);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task GetSession_WhenTheApiIsDown_StillAnswers()
    {
        // Arrange
        await Api.DisposeAsync();

        // Act
        using var response = await Host.GetSessionAsync();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static Task StayingSilentAsync(HttpContext context) => Task.Delay(Patience, context.RequestAborted);

    private Task ReceiveAsync(HttpContext context)
    {
        _ping.TrySetResult(context);

        return Task.CompletedTask;
    }
}
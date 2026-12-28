using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class ApiProxyFailureTests : ApiProxyTestBase
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private protected override TimeSpan? ActivityTimeout => TimeSpan.FromSeconds(2);

    [Test]
    public async Task Get_WhenTheApiIsDown_ReturnsBadGatewayProblem()
    {
        // Arrange
        await Api.DisposeAsync();

        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadGateway);
        (await ErrorCodeAsync(response)).ShouldBe("SERVICE_UNAVAILABLE");
    }

    [Test]
    public async Task Get_WhenTheApiDoesNotAnswer_ReturnsGatewayTimeoutProblem()
    {
        // Arrange
        Api.Respond = StayingSilentAsync;

        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.GatewayTimeout);
        (await ErrorCodeAsync(response)).ShouldBe("TIMEOUT");
    }

    [Test]
    public async Task Get_WhenTheBrowserAborts_CancelsTheApiRequest()
    {
        // Arrange
        var arrived = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var aborted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Api.Respond = new PendingApiCall(arrived, aborted, Patience).HandleAsync;
        using var browser = new CancellationTokenSource();

        // Act
        var pending = Spa.GetAsync("/api/users/me", browser.Token);
        await arrived.Task.WaitAsync(Patience);
        await browser.CancelAsync();

        // Assert
        await aborted.Task.WaitAsync(Patience);
        await Should.ThrowAsync<OperationCanceledException>(pending);
    }

    private static Task StayingSilentAsync(HttpContext context) => Task.Delay(Patience, context.RequestAborted);

    private static async Task<string?> ErrorCodeAsync(HttpResponseMessage response)
    {
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        return problem.RootElement.GetProperty("errorCode").GetString();
    }
}
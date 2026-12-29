using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class BffFailureTests : BffApiTestBase
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private protected override TimeSpan? ApiTimeout => TimeSpan.FromSeconds(2);

    [Test]
    public async Task Get_ApiDoesNotAnswer_ReturnsGatewayTimeout()
    {
        // Arrange
        Api.Respond = StayingSilentAsync;

        // Act
        using var response = await Spa.GetAsync("/bff/profile");

        // Assert
        await response.ShouldBeProblemAsync(HttpStatusCode.GatewayTimeout, "TIMEOUT");
    }

    [Test]
    public async Task Post_BrowserAborts_CancelsTheApiRequest()
    {
        // Arrange
        var arrived = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var aborted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Api.Respond = new PendingApiCall(arrived, aborted, Patience).HandleAsync;
        using var browser = new CancellationTokenSource();

        // Act
        var pending = Spa.SendAsync(BffOperation.All[3].ToRequest(), browser.Token);
        await arrived.Task.WaitAsync(Patience);
        await browser.CancelAsync();

        // Assert
        await aborted.Task.WaitAsync(Patience);
        await Should.ThrowAsync<OperationCanceledException>(pending);
    }

    private static Task StayingSilentAsync(HttpContext context) => Task.Delay(Patience, context.RequestAborted);
}
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>A passing failure of a read is tried again; anything that could change data is not.</summary>
[TestFixture]
public class ApiProxyRetryTests : ApiProxyTestBase
{
    private const int AllAttempts = 3;

    private int _status;

    [TestCase(StatusCodes.Status502BadGateway)]
    [TestCase(StatusCodes.Status503ServiceUnavailable)]
    public async Task Get_PassingFailure_IsTriedAgain(int status)
    {
        // Arrange
        _status = status;
        Api.Respond = FailingOnceAsync;

        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        Api.Requests.Count.ShouldBe(2);
    }

    [Test]
    public async Task Get_ApiThatKeepsFailing_GivesUpAfterThreeAttempts()
    {
        // Arrange
        _status = StatusCodes.Status503ServiceUnavailable;
        Api.Respond = FailingAsync;

        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        Api.Requests.Count.ShouldBe(AllAttempts);
    }

    [TestCase(StatusCodes.Status404NotFound)]
    [TestCase(StatusCodes.Status408RequestTimeout)]
    [TestCase(StatusCodes.Status429TooManyRequests)]
    [TestCase(StatusCodes.Status500InternalServerError)]
    [TestCase(StatusCodes.Status504GatewayTimeout)]
    public async Task Get_AnswerThatRepeatingWouldNotHelp_IsSentOnce(int status)
    {
        // Arrange
        _status = status;
        Api.Respond = FailingAsync;

        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        ((int)response.StatusCode).ShouldBe(status);
        Api.Requests.Count.ShouldBe(1);
    }

    [Test]
    public async Task Post_PassingFailure_IsSentOnce()
    {
        // Arrange
        _status = StatusCodes.Status503ServiceUnavailable;
        Api.Respond = FailingAsync;

        // Act
        using var response = await Spa.PostAsJsonAsync("/api/tenants", new { name = "Acme" });

        // Assert
        Api.Requests.Count.ShouldBe(1);
    }

    [Test]
    public async Task Get_WithABody_IsSentOnce()
    {
        // Arrange
        _status = StatusCodes.Status503ServiceUnavailable;
        Api.Respond = FailingAsync;
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
        request.Content = JsonContent.Create(new { name = "Acme" });

        // Act
        using var response = await Spa.SendAsync(request);

        // Assert
        Api.Requests.Count.ShouldBe(1);
    }

    [Test]
    public async Task Get_WithAnEmptyBody_IsStillTriedAgain()
    {
        // Arrange
        _status = StatusCodes.Status503ServiceUnavailable;
        Api.Respond = FailingAsync;
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
        request.Content = new ByteArrayContent([]);

        // Act
        using var response = await Spa.SendAsync(request);

        // Assert
        Api.Requests.Count.ShouldBe(AllAttempts);
    }

    [Test]
    public async Task Get_ApiAskingForALongPause_DoesNotHoldTheBrowser()
    {
        // Arrange
        Api.Respond = AskingToComeBackLaterAsync;

        // Act
        using var response = await Spa.GetAsync("/api/users/me").WaitAsync(TimeSpan.FromSeconds(10));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    private static Task AskingToComeBackLaterAsync(HttpContext context)
    {
        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        context.Response.Headers.RetryAfter = "60";

        return Task.CompletedTask;
    }

    private Task FailingAsync(HttpContext context)
    {
        context.Response.StatusCode = _status;

        return Task.CompletedTask;
    }

    private Task FailingOnceAsync(HttpContext context)
    {
        if (Api.Requests.Count == 1)
        {
            return FailingAsync(context);
        }

        return TypedResults.Ok(StubPlatformApi.User).ExecuteAsync(context);
    }
}
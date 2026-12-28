using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>The API sends its headers, and then the body never comes.</summary>
[TestFixture]
public class ApiProxyBrokenAnswerTests : ApiProxyTestBase
{
    private const int PromisedLength = 10;

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private protected override TimeSpan? ActivityTimeout => TimeSpan.FromSeconds(2);

    [Test]
    public async Task Get_AnswerCutOffBeforeItsBody_IsNotStored()
    {
        // Arrange
        Api.Respond = CuttingOffAsync;

        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        response.IsSuccessStatusCode.ShouldBeFalse();
        response.Headers.CacheControl!.NoStore.ShouldBeTrue();
        response.Headers.Contains("X-Content-Type-Options").ShouldBeTrue();
    }

    [Test]
    public async Task Get_AnswerThatStallsBeforeItsBody_ReportsATimeout()
    {
        // Arrange
        Api.Respond = StallingAsync;

        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.GatewayTimeout);
    }

    private static async Task CuttingOffAsync(HttpContext context)
    {
        context.Response.ContentLength = PromisedLength;
        await context.Response.Body.FlushAsync();
        // Gives the headers time to arrive, so that the answer breaks after them.
        await Task.Delay(TimeSpan.FromMilliseconds(500));
        context.Abort();
    }

    private static async Task StallingAsync(HttpContext context)
    {
        context.Response.ContentLength = PromisedLength;
        await context.Response.Body.FlushAsync();
        await Task.Delay(Patience, context.RequestAborted);
    }
}
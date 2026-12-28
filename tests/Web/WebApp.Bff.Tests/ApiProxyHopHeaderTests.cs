using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>A header named by Connection belongs to one hop only.</summary>
[TestFixture]
public class ApiProxyHopHeaderTests : ApiProxyTestBase
{
    private const string HopHeader = "X-Hop-Only";

    [Test]
    public async Task Get_HeaderNamedByConnectionInTheRequest_IsNotForwarded()
    {
        // Arrange
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
        request.Headers.Connection.Add(HopHeader);
        request.Headers.Add(HopHeader, "value");

        // Act
        using var response = await Spa.SendAsync(request);

        // Assert
        Api.Requests.ShouldHaveSingleItem().Headers.ContainsKey(HopHeader).ShouldBeFalse();
    }

    [Test]
    public async Task Get_HeaderNamedByConnectionInTheAnswer_IsNotPassedOn()
    {
        // Arrange
        Api.Respond = AnsweringWithHopHeaderAsync;

        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        response.Headers.Contains(HopHeader).ShouldBeFalse();
    }

    private static Task AnsweringWithHopHeaderAsync(HttpContext context)
    {
        context.Response.Headers.Connection = HopHeader;
        context.Response.Headers[HopHeader] = "value";

        return Task.CompletedTask;
    }
}
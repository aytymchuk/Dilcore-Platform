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

    [TestCase("X_Hop")]
    [TestCase("X.Hop")]
    public async Task Get_AnyTokenNamedByConnectionInTheRequest_IsNotForwarded(string name)
    {
        // Arrange
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
        request.Headers.Connection.Add(name);
        request.Headers.Add(name, "value");

        // Act
        using var response = await Spa.SendAsync(request);

        // Assert
        Api.Requests.ShouldHaveSingleItem().Headers.ContainsKey(name).ShouldBeFalse();
    }

    [Test]
    public async Task Post_ContentHeaderNamedByConnection_IsForwardedWithoutIt()
    {
        // Arrange
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/tenants");
        request.Content = new StringContent("{}");
        request.Headers.Connection.Add("Content-Type");

        // Act
        using var response = await Spa.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        Api.Requests.ShouldHaveSingleItem().Headers.ContainsKey("Content-Type").ShouldBeFalse();
    }

    [Test]
    public async Task Get_ConnectionNamingNoHeader_IsForwarded()
    {
        // Arrange
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
        request.Headers.TryAddWithoutValidation("Connection", "not a@name");

        // Act
        using var response = await Spa.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [TestCase(HopHeader)]
    [TestCase("X_Hop")]
    public async Task Get_HeaderNamedByConnectionInTheAnswer_IsNotPassedOn(string name)
    {
        // Arrange
        Api.Respond = AnsweringWithHopHeader(name);

        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        response.Headers.Contains(name).ShouldBeFalse();
    }

    private static RequestDelegate AnsweringWithHopHeader(string name)
    {
        Task AnswerAsync(HttpContext context)
        {
            context.Response.Headers.Connection = name;
            context.Response.Headers[name] = "value";

            return Task.CompletedTask;
        }

        return AnswerAsync;
    }
}
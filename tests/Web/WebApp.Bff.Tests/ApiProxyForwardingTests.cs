using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class ApiProxyForwardingTests : ApiProxyTestBase
{
    private const string ApiCsp = "default-src *";

    [TestCase("/api/users", "/users", "")]
    [TestCase("/api/users/me?full=true", "/users/me", "?full=true")]
    [TestCase("/api/tenants", "/tenants", "")]
    [TestCase("/api/tenants/current", "/tenants/current", "")]
    public async Task Get_ProxiedPath_ForwardsWithoutTheApiPrefix(string path, string forwarded, string query)
    {
        // Act
        using var response = await Spa.GetAsync(path);

        // Assert
        var request = Api.Requests.ShouldHaveSingleItem();
        request.Path.ShouldBe(forwarded);
        request.Query.ShouldBe(query);
    }

    [Test]
    public async Task Get_WithSession_SendsTheServerTokenAndTenant()
    {
        // Arrange
        Spa.DefaultRequestHeaders.Add("x-tenant", "acme");

        // Act
        using var response = await Spa.GetAsync("/api/tenants/current");

        // Assert
        var headers = Api.Requests.ShouldHaveSingleItem().Headers;
        headers["Authorization"].ShouldBe("Bearer access-token-1");
        headers["x-tenant"].ShouldBe("acme");
        headers["Host"].ShouldBe(new Uri(Api.Url).Authority);
    }

    [TestCase("Authorization", "Bearer from-the-browser")]
    [TestCase("Cookie", "extra=1")]
    [TestCase("X-Forwarded-Host", "evil.example.com")]
    [TestCase("X-Forwarded-For", "10.0.0.1")]
    [TestCase("Forwarded", "for=10.0.0.1")]
    public async Task Get_WithBrowserHeader_DoesNotForwardIt(string name, string value)
    {
        // Arrange
        Spa.DefaultRequestHeaders.TryAddWithoutValidation(name, value);

        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        var headers = Api.Requests.ShouldHaveSingleItem().Headers;
        headers.GetValueOrDefault(name, string.Empty).ShouldNotContain(value);
        headers.ContainsKey("Cookie").ShouldBeFalse();
    }

    [Test]
    public async Task Get_AfterTheAccessTokenExpires_SendsTheNewOne()
    {
        // Arrange
        Host.Time.Advance(TimeSpan.FromHours(2));

        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        Api.Requests.ShouldHaveSingleItem().Headers["Authorization"].ShouldBe("Bearer access-token-2");
    }

    [Test]
    public async Task Get_WhenTheApiSetsCookiesAndCaching_DoesNotReturnThem()
    {
        // Arrange
        Api.Respond = AnswerWithUnwantedHeadersAsync;

        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        response.Headers.CacheControl!.ToString().ShouldBe("no-store");
        response.Headers.GetValues("Content-Security-Policy").ShouldHaveSingleItem().ShouldNotBe(ApiCsp);
    }

    [TestCase("Location", "https://platform-api.internal/tenants/current")]
    [TestCase("Server", "platform-api")]
    [TestCase("X-Powered-By", "ASP.NET")]
    [TestCase("Access-Control-Allow-Origin", "*")]
    [TestCase("Access-Control-Allow-Credentials", "true")]
    public async Task Get_WhenTheApiDescribesItself_DoesNotReturnTheHeader(string name, string value)
    {
        // Arrange
        Api.Respond = new HeaderAnswer(name, value).WriteAsync;

        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        response.Headers.Contains(name).ShouldBeFalse();
    }

    [TestCase(400)]
    [TestCase(401)]
    [TestCase(403)]
    [TestCase(500)]
    public async Task Get_WhenTheApiFails_ReturnsItsProblemUnchanged(int status)
    {
        // Arrange
        const string body = """{"errorCode":"FROM_THE_API"}""";
        var problem = TypedResults.Text(body, "application/problem+json", statusCode: status);
        Api.Respond = problem.ExecuteAsync;

        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        ((int)response.StatusCode).ShouldBe(status);
        (await response.Content.ReadAsStringAsync()).ShouldBe(body);
    }

    [TestCase("/api/users/%2e%2e/blueprints")]
    [TestCase("/api/users/%2E%2E%2Fblueprints")]
    [TestCase("/api/tenants/..%2F..%2Fadmin")]
    public async Task Get_WithEncodedDotSegments_StaysInTheAllowedAreas(string path)
    {
        // Act
        using var response = await Spa.GetAsync(path);

        // Assert
        Api.Requests.ShouldAllBe(request => IsAllowedArea(request.Path));
    }

    [TestCase("/api/users/..%2Fblueprints")]
    [TestCase("/api/tenants/current%2fmore")]
    [TestCase("/api/users/a%5Cb")]
    [TestCase("/api/users/..%5C..%5Cblueprints")]
    [TestCase("/api/users/%252E%252E%252Fblueprints")]
    public async Task Get_WithEncodedSeparator_ReturnsNotFound(string path)
    {
        // Act
        using var response = await Spa.GetAsync(path);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        Api.Requests.ShouldBeEmpty();
    }

    private static bool IsAllowedArea(string path)
    {
        var segments = Uri.UnescapeDataString(path).Split('/');
        var isAllowedRoot = segments is [_, "users" or "tenants", ..];

        return isAllowedRoot && segments.All(segment => segment != "..");
    }

    private static Task AnswerWithUnwantedHeadersAsync(HttpContext context)
    {
        context.Response.Headers.SetCookie = "api-session=1";
        context.Response.Headers.CacheControl = "public, max-age=600";
        context.Response.Headers.ContentSecurityPolicy = ApiCsp;

        return Task.CompletedTask;
    }
}
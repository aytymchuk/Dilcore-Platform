using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>A connection that drops is a passing failure too, although there is no answer to read.</summary>
[TestFixture]
public class ApiProxyConnectionRetryTests : ApiProxyTestBase
{
    private readonly AttemptCounter _attempts = new();

    [SetUp]
    public void ForgetAttempts() => _attempts.Reset();

    private protected override void AddServices(IServiceCollection services) =>
        services.AddHttpClient("platform-api").AddHttpMessageHandler(CreateHandler);

    [Test]
    public async Task Get_LostConnection_IsTriedAgain()
    {
        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        _attempts.Count.ShouldBeGreaterThan(1);
    }

    private FailingOnceHandler CreateHandler() => new(_attempts);
}
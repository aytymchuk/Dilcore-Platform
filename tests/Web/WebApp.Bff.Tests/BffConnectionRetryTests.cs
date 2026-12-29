using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>A connection that drops is a passing failure too, although there is no answer to read.</summary>
[TestFixture]
public class BffConnectionRetryTests : BffApiTestBase
{
    private readonly AttemptCounter _attempts = new();

    [SetUp]
    public void ForgetAttempts() => _attempts.Reset();

    private protected override void AddServices(IServiceCollection services) =>
        services.ConfigureAll<HttpClientFactoryOptions>(LoseTheFirstRequest);

    [Test]
    public async Task Get_LostConnection_IsTriedAgain()
    {
        // Act
        using var response = await Spa.GetAsync("/bff/profile");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        _attempts.Count.ShouldBeGreaterThan(1);
    }

    // Added last, so that it sits below the retry.
    private void LoseTheFirstRequest(HttpClientFactoryOptions options) =>
        options.HttpMessageHandlerBuilderActions.Add(AddFailingHandler);

    private void AddFailingHandler(HttpMessageHandlerBuilder builder) =>
        builder.AdditionalHandlers.Add(new FailingOnceHandler(_attempts));
}
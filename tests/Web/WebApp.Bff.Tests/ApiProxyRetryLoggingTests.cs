using System.Net.Http.Json;
using Dilcore.Tests.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>A retried call leaves a trace of what went wrong and how often it was tried.</summary>
[TestFixture]
public class ApiProxyRetryLoggingTests : ApiProxyTestBase
{
    private const string Attempt = "Attempt ";
    private const string GaveUp = "Gave up";

    private readonly ListLogger _logger = new();

    private int _failures;

    [SetUp]
    public void ForgetLogs() => _logger.Clear();

    private protected override void AddServices(IServiceCollection services) =>
        services.AddSingleton<ILoggerProvider>(new ListLoggerProvider(_logger));

    [Test]
    public async Task Get_ApiThatKeepsFailing_LogsEveryAttemptAndGivingUp()
    {
        // Arrange
        _failures = int.MaxValue;
        Api.Respond = FailingAsync;

        // Act
        using var response = await Spa.GetAsync("/api/users/me?secret=1");

        // Assert
        var logs = Logs(Attempt);
        logs.Count.ShouldBe(2);
        logs[0].ShouldStartWith($"Attempt 1 of 3 of GET {Api.Url}/users/me failed with status 503.");
        logs[1].ShouldStartWith("Attempt 2 of 3");
        Logs(GaveUp).ShouldHaveSingleItem()
            .ShouldBe($"Gave up on GET {Api.Url}/users/me after 3 attempts, the last failed with status 503.");
    }

    [Test]
    public async Task Get_ApiThatRecovers_LogsTheFailedAttemptOnly()
    {
        // Arrange
        _failures = 1;
        Api.Respond = FailingAsync;

        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        Logs(Attempt).ShouldHaveSingleItem();
        Logs(GaveUp).ShouldBeEmpty();
    }

    [Test]
    public async Task Post_FailedCommand_LogsNoRetry()
    {
        // Arrange
        _failures = int.MaxValue;
        Api.Respond = FailingAsync;

        // Act
        using var response = await Spa.PostAsJsonAsync("/api/tenants", new { name = "Acme" });

        // Assert
        Logs(Attempt).ShouldBeEmpty();
        Logs(GaveUp).ShouldBeEmpty();
    }

    [Test]
    public async Task Get_ApiThatIsDown_LogsTheError()
    {
        // Arrange
        await Api.DisposeAsync();

        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        Logs(Attempt)[0].ShouldContain("failed with HttpRequestException: ");
    }

    [TestCase(2, 3)]
    [TestCase(1, 2)]
    public async Task Get_FailureThatIsNotRepeated_LogsHowItEnded(int unavailable, int attempts)
    {
        // Arrange
        _failures = unavailable;
        Api.Respond = FailingThenBreakingAsync;

        // Act
        using var response = await Spa.GetAsync("/api/users/me");

        // Assert
        Api.Requests.Count.ShouldBe(attempts);
        Logs(GaveUp).ShouldHaveSingleItem()
            .ShouldEndWith($"after {attempts} attempts, the last failed with status 500.");
    }

    private List<string> Logs(string start) =>
        _logger.Logs.Where(log => log.StartsWith(start, StringComparison.Ordinal)).ToList();

    private Task FailingThenBreakingAsync(HttpContext context)
    {
        var isUnavailable = Api.Requests.Count <= _failures;
        context.Response.StatusCode = isUnavailable
            ? StatusCodes.Status503ServiceUnavailable
            : StatusCodes.Status500InternalServerError;

        return Task.CompletedTask;
    }

    private Task FailingAsync(HttpContext context)
    {
        if (Api.Requests.Count > _failures)
        {
            return TypedResults.Ok(StubPlatformApi.User).ExecuteAsync(context);
        }

        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;

        return Task.CompletedTask;
    }
}
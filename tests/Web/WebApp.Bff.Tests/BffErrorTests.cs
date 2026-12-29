using Dilcore.Tests.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>Errors say something safe, and the log says what happened without personal data.</summary>
[TestFixture]
public class BffErrorTests : BffApiTestBase
{
    private const string General = "Something went wrong. Try again.";

    private readonly ListLogger _logger = new();

    private int _status;

    [SetUp]
    public void ForgetLogs() => _logger.Clear();

    private protected override void AddServices(IServiceCollection services) =>
        services.AddSingleton<ILoggerProvider>(new ListLoggerProvider(_logger));

    [TestCase(400, "UNEXPECTED_ERROR")]
    [TestCase(400, "SOMETHING_NEW")]
    [TestCase(418, null)]
    [TestCase(404, null)]
    [TestCase(500, "UNEXPECTED_ERROR")]
    public async Task Get_UnknownError_SaysSomethingGeneral(int status, string? code)
    {
        // Arrange
        Api.Respond = new ProblemAnswer(status, code, "Mongo at db.internal failed.").WriteAsync;

        // Act
        using var response = await Spa.GetAsync("/bff/profile");

        // Assert
        var problem = await response.ShouldBeProblemAsync((HttpStatusCode)status, "UNEXPECTED_ERROR");
        problem.GetProperty("detail").GetString().ShouldBe(General);
        problem.GetProperty("traceId").GetString().ShouldBe(ProblemAnswer.TraceId);
        problem.ToString().ShouldNotContain("internal");
    }

    [Test]
    public async Task Get_KnownError_KeepsTheTextOfTheApi()
    {
        // Arrange
        Api.Respond = new ProblemAnswer(409, "CONFLICT", "A workspace with this name exists.").WriteAsync;

        // Act
        using var response = await Spa.GetAsync("/bff/profile");

        // Assert
        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.Conflict, "CONFLICT");
        problem.GetProperty("detail").GetString().ShouldBe("A workspace with this name exists.");
    }

    [TestCase(409, "CONFLICT")]
    [TestCase(500, "UNEXPECTED_ERROR")]
    public async Task Get_FailedAnswer_IsLoggedWithoutPersonalDataOrTokens(int status, string code)
    {
        // Arrange
        const string detail = "User 'ada@example.com' sent Bearer access-token-1 and eyJhbGc.eyJzdWI.c2ln";
        Api.Respond = new ProblemAnswer(status, code, detail).WriteAsync;

        // Act
        using var response = await Spa.GetAsync("/bff/profile");

        // Assert
        var logs = string.Join('\n', _logger.Logs);
        logs.ShouldContain(ProblemAnswer.TraceId);
        logs.ShouldContain("User '[removed]' sent [removed] and [removed]");
        logs.ShouldNotContain("ada@example.com");
        logs.ShouldNotContain("access-token-1");
    }

    [TestCase(200)]
    [TestCase(302)]
    public async Task Get_AnswerThatCannotBeRead_ReturnsBadGateway(int status)
    {
        // Arrange
        _status = status;
        Api.Respond = WriteHtmlAsync;

        // Act
        using var response = await Spa.GetAsync("/bff/profile");

        // Assert
        await response.ShouldBeProblemAsync(HttpStatusCode.BadGateway, "UNEXPECTED_ERROR");
        response.Headers.Location.ShouldBeNull();
    }

    [Test]
    public async Task Get_EmptyAnswer_ReturnsBadGateway()
    {
        // Arrange
        Api.Respond = AnswerNothingAsync;

        // Act
        using var response = await Spa.GetAsync("/bff/profile");

        // Assert
        await response.ShouldBeProblemAsync(HttpStatusCode.BadGateway, "UNEXPECTED_ERROR");
    }

    private static Task AnswerNothingAsync(HttpContext context) => Task.CompletedTask;

    private Task WriteHtmlAsync(HttpContext context)
    {
        context.Response.StatusCode = _status;
        context.Response.Headers.Location = "https://platform-api.internal/";

        return context.Response.WriteAsync("<html></html>");
    }
}
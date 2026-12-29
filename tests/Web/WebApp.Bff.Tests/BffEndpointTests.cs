using Microsoft.AspNetCore.Http;

namespace Dilcore.WebApp.Bff.Tests;

/// <summary>Every endpoint against the stub API: success, refusals, failures and invalid input.</summary>
[TestFixture]
public class BffEndpointTests : BffApiTestBase
{
    [TestCaseSource(typeof(BffOperation), nameof(BffOperation.All))]
    public async Task Send_WithSession_CallsItsApiOperationOnce(BffOperation operation)
    {
        // Act
        using var response = await Spa.SendAsync(operation.ToRequest());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl!.NoStore.ShouldBeTrue();
        var request = Api.Requests.ShouldHaveSingleItem();
        request.Method.ShouldBe(operation.ApiMethod);
        request.Path.ShouldBe(operation.ApiPath);
        request.Headers["Authorization"].ShouldBe("Bearer access-token-1");
    }

    [TestCaseSource(typeof(BffOperation), nameof(BffOperation.All))]
    public async Task Send_ApiRefuses401_ReturnsUnauthorized(BffOperation operation)
    {
        await ShouldTranslateAsync(operation, new ProblemAnswer(401, "UNAUTHORIZED", "Token."), "UNAUTHORIZED");
    }

    [TestCaseSource(typeof(BffOperation), nameof(BffOperation.All))]
    public async Task Send_ApiRefuses403_ReturnsForbidden(BffOperation operation)
    {
        await ShouldTranslateAsync(operation, new ProblemAnswer(403, "FORBIDDEN", "Policy."), "FORBIDDEN");
    }

    [TestCaseSource(typeof(BffOperation), nameof(BffOperation.All))]
    public async Task Send_ApiAnswersNotFound_ReturnsNotFound(BffOperation operation)
    {
        await ShouldTranslateAsync(operation, new ProblemAnswer(404, "NOT_FOUND", "Missing."), "NOT_FOUND");
    }

    [TestCaseSource(typeof(BffOperation), nameof(BffOperation.All))]
    public async Task Send_ApiAnswersConflict_ReturnsConflict(BffOperation operation)
    {
        await ShouldTranslateAsync(operation, new ProblemAnswer(409, "CONFLICT", "Changed."), "CONFLICT");
    }

    [TestCaseSource(typeof(BffOperation), nameof(BffOperation.All))]
    public async Task Send_ApiRejectsTheInput_ReturnsItsFieldErrors(BffOperation operation)
    {
        // Arrange
        Api.Respond = RejectInputAsync;

        // Act
        using var response = await Spa.SendAsync(operation.ToRequest());

        // Assert
        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "DATA_VALIDATION_FAILED");
        problem.GetProperty("errors").GetProperty("name")[0].GetString().ShouldBe("Name is required");
    }

    [TestCaseSource(typeof(BffOperation), nameof(BffOperation.All))]
    public async Task Send_ApiIsDown_ReturnsUnavailable(BffOperation operation)
    {
        // Arrange
        await Api.DisposeAsync();

        // Act
        using var response = await Spa.SendAsync(operation.ToRequest());

        // Assert
        await response.ShouldBeProblemAsync(HttpStatusCode.BadGateway, "SERVICE_UNAVAILABLE");
    }

    private async Task ShouldTranslateAsync(BffOperation operation, ProblemAnswer answer, string code)
    {
        // Arrange
        Api.Respond = answer.WriteAsync;

        // Act
        using var response = await Spa.SendAsync(operation.ToRequest());

        // Assert
        await response.ShouldBeProblemAsync((HttpStatusCode)answer.Status, code);
    }

    private static Task RejectInputAsync(HttpContext context)
    {
        var errors = new Dictionary<string, string[]> { ["name"] = ["Name is required"] };
        var extensions = new Dictionary<string, object?> { ["errorCode"] = "DATA_VALIDATION_FAILED" };

        return TypedResults.ValidationProblem(errors, extensions: extensions).ExecuteAsync(context);
    }
}
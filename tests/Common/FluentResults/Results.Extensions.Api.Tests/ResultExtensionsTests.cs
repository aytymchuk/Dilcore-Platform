using System.Text.Json;
using Dilcore.Results.Abstractions;
using FluentResults;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Shouldly;

namespace Dilcore.Results.Extensions.Api.Tests;

public class ResultExtensionsTests
{
    [Test]
    public void ToMinimalApiResult_Success_ReturnsOk()
    {
        // Arrange
        var result = Result.Ok("Success");

        // Act
        var apiResult = result.ToMinimalApiResult();

        // Assert
        apiResult.ShouldBeOfType<Ok<string>>();
        ((Ok<string>)apiResult).Value.ShouldBe("Success");
    }

    [Test]
    public void ToMinimalApiResult_VoidSuccess_ReturnsOk()
    {
        // Arrange
        var result = Result.Ok();

        // Act
        var apiResult = result.ToMinimalApiResult();

        // Assert
        apiResult.ShouldBeOfType<Ok>();
    }

    [Test]
    public void ToMinimalApiResult_ValidationError_ReturnsBadRequest()
    {
        // Arrange
        var result = Result.Fail(new ValidationError("Invalid input"));

        // Act
        var apiResult = result.ToMinimalApiResult();

        // Assert
        var problem = apiResult.ShouldBeOfType<ProblemHttpResult>();
        problem.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        problem.ProblemDetails.Title.ShouldBe("Validation Error");
        problem.ProblemDetails.Detail.ShouldBe("Invalid input");
        problem.ProblemDetails.Extensions["errorCode"].ShouldBe("VALIDATION_ERROR");
    }

    [Test]
    public void ToMinimalApiResult_ValidationErrorWithPath_ReturnsTheErrorsByPath()
    {
        // Arrange
        var result = Result.Fail(new ValidationError("Taken.") { Path = "fields[2].fields[0]" });

        // Act
        var apiResult = result.ToMinimalApiResult();

        // Assert
        ErrorsOf(apiResult).ShouldBe("{\"fields[2].fields[0]\":[\"Taken.\"]}");
    }

    [Test]
    public void ToMinimalApiResult_MultipleErrorsWithPaths_GroupsAllErrorsByPath()
    {
        // Arrange
        var result = Result.Fail(new IError[]
        {
            new ValidationError("Expected a number.") { Path = "price" },
            new ValidationError("Expected a string.") { Path = "address.city" },
            new ValidationError("Must be positive.") { Path = "price" }
        });

        // Act
        var apiResult = result.ToMinimalApiResult();

        // Assert
        ErrorsOf(apiResult).ShouldBe("{\"price\":[\"Expected a number.\",\"Must be positive.\"],\"address.city\":[\"Expected a string.\"]}");
    }

    [Test]
    public void ToMinimalApiResult_MixedLocatedAndUnlocatedErrors_PutsUnlocatedUnderEmptyKey()
    {
        // Arrange
        var result = Result.Fail(new IError[]
        {
            new ValidationError("General failure."),
            new ValidationError("Expected a boolean.") { Path = "isActive" },
            new Error("Plain failure.")
        });

        // Act
        var apiResult = result.ToMinimalApiResult();

        // Assert
        ErrorsOf(apiResult).ShouldBe("{\"\":[\"General failure.\",\"Plain failure.\"],\"isActive\":[\"Expected a boolean.\"]}");
    }

    [Test]
    public void ToMinimalApiResult_ConflictErrorWithPath_KeepsItsStatusAndReturnsTheErrorsByPath()
    {
        // Arrange
        var result = Result.Fail(new ConflictError("Taken.", "NAME_TAKEN") { Path = "references[1]" });

        // Act
        var apiResult = result.ToMinimalApiResult();

        // Assert
        var problem = apiResult.ShouldBeOfType<ProblemHttpResult>();
        problem.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
        problem.ProblemDetails.Extensions["errorCode"].ShouldBe("NAME_TAKEN");
        JsonSerializer.Serialize(problem.ProblemDetails.Extensions["errors"])
            .ShouldBe("""{"references[1]":["Taken."]}""");
    }

    [Test]
    public void ToMinimalApiResult_ValidationErrorWithoutPath_ReturnsTheErrorsAsAList()
    {
        // Arrange
        var result = Result.Fail(new ValidationError("Taken."));

        // Act
        var apiResult = result.ToMinimalApiResult();

        // Assert
        ErrorsOf(apiResult).ShouldBe("[{\"message\":\"Taken.\"}]");
    }

    private static string ErrorsOf(IResult apiResult)
    {
        var problem = apiResult.ShouldBeOfType<ProblemHttpResult>();
        return JsonSerializer.Serialize(problem.ProblemDetails.Extensions["errors"], JsonSerializerOptions.Web);
    }

    [Test]
    public void ToMinimalApiResult_BlockedError_ReturnsConflictWithTheBlockers()
    {
        // Arrange
        var blocker = new Blocker(Guid.CreateVersion7(), "Order", "basedOn");
        var result = Result.Fail(new BlockedError("Blocked", [blocker], 3));

        // Act
        var apiResult = result.ToMinimalApiResult();

        // Assert
        var problem = apiResult.ShouldBeOfType<ProblemHttpResult>();
        problem.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
        problem.ProblemDetails.Extensions["errorCode"].ShouldBe("CONFLICT");
        var json = JsonSerializer.Serialize(problem.ProblemDetails.Extensions["blockers"], JsonSerializerOptions.Web);
        json.ShouldContain("\"total\":3");
        json.ShouldContain("\"name\":\"Order\"");
    }

    [Test]
    public void ToMinimalApiResult_NotFoundError_ReturnsNotFound()
    {
        // Arrange
        var result = Result.Fail(new NotFoundError("User not found"));

        // Act
        var apiResult = result.ToMinimalApiResult();

        // Assert
        var problem = apiResult.ShouldBeOfType<ProblemHttpResult>();
        problem.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        problem.ProblemDetails.Title.ShouldBe("Resource Not Found");
        problem.ProblemDetails.Extensions["errorCode"].ShouldBe("NOT_FOUND");
    }

    [Test]
    public void ToMinimalApiResult_MultipleErrors_ReturnsFirstErrorStatus()
    {
        // Arrange
        var result = Result.Fail(new Error[]
        {
            new ValidationError("Field 1 invalid"),
            new NotFoundError("Related resource not found")
        });

        // Act
        var apiResult = result.ToMinimalApiResult();

        // Assert
        var problem = apiResult.ShouldBeOfType<ProblemHttpResult>();
        problem.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        problem.ProblemDetails.Title.ShouldBe("Validation Error");
        AssertSerializedErrorMessages(problem.ProblemDetails.Extensions["errors"]);
    }

    private static void AssertSerializedErrorMessages(object? errors)
    {
        errors.ShouldNotBeNull();
        var json = System.Text.Json.JsonSerializer.Serialize(errors);
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var errorArray = doc.RootElement.EnumerateArray().ToList();

        errorArray.Count.ShouldBe(2);
        errorArray[0].GetProperty("Message").GetString().ShouldBe("Field 1 invalid");
        errorArray[1].GetProperty("Message").GetString().ShouldBe("Related resource not found");
    }
}
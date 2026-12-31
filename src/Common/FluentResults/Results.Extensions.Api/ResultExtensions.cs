using Dilcore.Results.Abstractions;
using FluentResults;
using Microsoft.AspNetCore.Http;

namespace Dilcore.Results.Extensions.Api;

public static class ResultExtensions
{
    public static IResult ToMinimalApiResult<T>(this Result<T> result)
    {
        if (result.IsSuccess)
        {
            return Microsoft.AspNetCore.Http.Results.Ok(result.Value);
        }

        return result.ToProblemDetails();
    }

    public static IResult ToMinimalApiResult<T>(this Result<T> result, Func<T, IResult> onSuccess)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);

        if (result.IsSuccess)
        {
            return onSuccess(result.Value);
        }

        return result.ToProblemDetails();
    }

    public static IResult ToMinimalApiResult(this Result result)
    {
        if (result.IsSuccess)
        {
            return Microsoft.AspNetCore.Http.Results.Ok();
        }

        return result.ToProblemDetails();
    }

    private static IResult ToProblemDetails(this ResultBase result)
    {
        if (result.Errors.Count == 0)
        {
            return Microsoft.AspNetCore.Http.Results.Problem(statusCode: StatusCodes.Status500InternalServerError, title: "An unexpected error occurred.");
        }

        return CreateProblemDetails(result);
    }

    private static IResult CreateProblemDetails(ResultBase result)
    {
        var error = result.Errors[0]; // Use primary error for main status
        var (statusCode, title, code) = ResolveProblemDetails(error);
        var extensions = CreateProblemExtensions(result, code);
        AddBlockers(extensions, error);

        return Microsoft.AspNetCore.Http.Results.Problem(
            statusCode: statusCode,
            title: title,
            detail: error.Message,
            type: ProblemDetailsHelper.BuildTypeUri(code),
            extensions: extensions
        );
    }

    private static void AddBlockers(Dictionary<string, object?> extensions, IError error)
    {
        if (error is BlockedError blocked)
        {
            extensions[ProblemDetailsFields.Blockers] = new { total = blocked.Total, items = blocked.Items };
        }
    }

    private static (int StatusCode, string Title, string Code) ResolveProblemDetails(IError error)
    {
        // Default to 400 Bad Request
        var (type, code) = error is AppError appError
            ? (appError.Type, appError.Code)
            : (ErrorType.Failure, ProblemDetailsConstants.UnexpectedError);

        var (statusCode, title) = MapErrorType(type);
        return (statusCode, title, code);
    }

    private static (int StatusCode, string Title) MapErrorType(ErrorType type)
    {
        return type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Validation Error"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Resource Not Found"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            ErrorType.Unauthorized => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            ErrorType.Forbidden => (StatusCodes.Status403Forbidden, "Forbidden"),
            ErrorType.Unexpected => (StatusCodes.Status500InternalServerError, "Internal Server Error"),
            ErrorType.Failure => (StatusCodes.Status400BadRequest, "Bad Request"),
            _ => (StatusCodes.Status400BadRequest, "Bad Request")
        };
    }

    private static Dictionary<string, object?> CreateProblemExtensions(ResultBase result, string code)
    {
        return new Dictionary<string, object?>
        {
            { ProblemDetailsFields.ErrorCode, code },
            { ProblemDetailsFields.Errors, DescribeErrors(result) }
        };
    }

    // An error about one value is listed under its place, so that an app can show it there.
    private static object DescribeErrors(ResultBase result)
    {
        if (result.Errors.Any(HasPath))
        {
            return GroupErrorsByPath(result.Errors);
        }

        return result.Errors.Select(ToErrorMessage).ToArray();
    }

    private static bool HasPath(IError error) =>
        error is AppError { Path: not null };

    private static Dictionary<string, string[]> GroupErrorsByPath(IReadOnlyList<IError> errors)
    {
        var grouped = new Dictionary<string, List<string>>();
        foreach (var error in errors)
        {
            AddErrorToGroup(grouped, error);
        }

        return ToMessageArrays(grouped);
    }

    private static void AddErrorToGroup(Dictionary<string, List<string>> grouped, IError error)
    {
        var key = ResolveErrorPath(error);
        if (!grouped.TryGetValue(key, out var messages))
        {
            messages = [];
            grouped[key] = messages;
        }

        messages.Add(error.Message);
    }

    private static string ResolveErrorPath(IError error) =>
        error is AppError { Path: { } path } ? path : string.Empty;

    private static Dictionary<string, string[]> ToMessageArrays(Dictionary<string, List<string>> grouped)
    {
        var output = new Dictionary<string, string[]>(grouped.Count);
        foreach (var pair in grouped)
        {
            output[pair.Key] = pair.Value.ToArray();
        }

        return output;
    }

    private static object ToErrorMessage(IError error) =>
        new { error.Message };
}
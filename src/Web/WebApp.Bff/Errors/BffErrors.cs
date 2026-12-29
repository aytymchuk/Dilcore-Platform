using Dilcore.Results.Abstractions;
using Dilcore.WebApp.Bff.Constants;

namespace Dilcore.WebApp.Bff.Errors;

/// <summary>The failures the BFF finds itself, without asking the API.</summary>
internal static class BffErrors
{
    public static BffError NotAllowed() => new(
        StatusCodes.Status403Forbidden, ProblemDetailsConstants.Forbidden, ErrorMessages.NotAllowed);

    public static BffError NotSignedIn() => new(
        StatusCodes.Status401Unauthorized, ProblemDetailsConstants.Unauthorized, ErrorMessages.NotSignedIn);

    public static BffError NotSetUp() => new(
        StatusCodes.Status503ServiceUnavailable, ProblemDetailsConstants.ServiceUnavailable, ErrorMessages.NotSetUp);

    public static BffError UnreadableRequest() => new(
        StatusCodes.Status400BadRequest, ProblemDetailsConstants.InvalidRequest, ErrorMessages.UnreadableRequest);

    public static BffError UnknownWorkspace() => new(
        StatusCodes.Status400BadRequest, ProblemDetailsConstants.TenantNotResolved, ErrorMessages.UnknownWorkspace);

    public static BffError UnreadableAnswer() => new(
        StatusCodes.Status502BadGateway, ProblemDetailsConstants.UnexpectedError, ErrorMessages.General);
}
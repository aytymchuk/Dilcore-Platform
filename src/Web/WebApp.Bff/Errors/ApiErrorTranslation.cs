using System.Text.Json;
using Dilcore.Results.Abstractions;
using Dilcore.WebApi.Client.Errors;
using Dilcore.WebApp.Bff.Constants;

namespace Dilcore.WebApp.Bff.Errors;

/// <summary>Turns a failure of the client into one the browser may hear of.</summary>
internal static class ApiErrorTranslation
{
    private const string NetworkCode = "NETWORK_ERROR";
    private const string CancelledCode = "CANCELLED";
    private const string ErrorsKey = "errors";
    private const string BlockersKey = "blockers";
    private const int ClientClosedRequest = 499;

    /// <summary>Errors that the person can act on, so the text of the API is kept.</summary>
    private static readonly string[] CodesWithApiText =
    [
        ProblemDetailsConstants.ValidationError,
        ProblemDetailsConstants.DataValidationFailed,
        ProblemDetailsConstants.InvalidRequest,
        ProblemDetailsConstants.NotFound,
        ProblemDetailsConstants.Conflict,
        ProblemDetailsConstants.EntitySchemaNameTaken,
        ProblemDetailsConstants.RelationshipNameTaken,
        ProblemDetailsConstants.RelatedRelationshipNameTaken,
        ProblemDetailsConstants.RelationshipSchemaNameRetired,
        ProblemDetailsConstants.RelatedRelationshipSchemaNameRetired,
        ProblemDetailsConstants.ModelBusy,
        ProblemDetailsConstants.TenantNotResolved
    ];

    private static readonly int[] StatusesWithApiText =
    [
        StatusCodes.Status400BadRequest,
        StatusCodes.Status404NotFound,
        StatusCodes.Status409Conflict,
        StatusCodes.Status422UnprocessableEntity
    ];

    public static BffError Translate(ApiError error)
    {
        var translated = TransportFailure(error) ?? Answer(error);
        translated.TraceId = error.TraceId;

        return translated;
    }

    private static BffError? TransportFailure(ApiError error) => error.Code switch
    {
        NetworkCode => new BffError(
            StatusCodes.Status502BadGateway, ProblemDetailsConstants.ServiceUnavailable, ErrorMessages.Unreachable),
        ProblemDetailsConstants.Timeout => new BffError(
            StatusCodes.Status504GatewayTimeout, ProblemDetailsConstants.Timeout, ErrorMessages.TooSlow),
        CancelledCode => new BffError(
            ClientClosedRequest, ProblemDetailsConstants.OperationCancelled, ErrorMessages.Cancelled),
        _ => null
    };

    private static BffError Answer(ApiError error)
    {
        // A success that could not be read, or a redirect.
        if (error.StatusCode < StatusCodes.Status400BadRequest)
        {
            return BffErrors.UnreadableAnswer();
        }

        return Refusal(error.StatusCode) ?? Failure(error);
    }

    private static BffError? Refusal(int status) => status switch
    {
        StatusCodes.Status401Unauthorized => new BffError(
            status, ProblemDetailsConstants.Unauthorized, ErrorMessages.NotSignedIn),
        StatusCodes.Status403Forbidden => new BffError(
            status, ProblemDetailsConstants.Forbidden, ErrorMessages.Forbidden),
        _ => null
    };

    // Only a code the API sent counts, so that a wrong address is not taken for a missing record.
    private static BffError Failure(ApiError error)
    {
        var code = error.ReportedCode ?? ProblemDetailsConstants.UnexpectedError;
        var hasApiText = CodesWithApiText.Contains(code) && StatusesWithApiText.Contains(error.StatusCode);
        if (hasApiText)
        {
            return Explained(error, code);
        }

        return new BffError(error.StatusCode, ProblemDetailsConstants.UnexpectedError, ErrorMessages.General);
    }

    private static BffError Explained(ApiError error, string code) => new(error.StatusCode, code, error.Message)
    {
        FieldErrors = FieldErrors(error),
        Blockers = Blockers(error)
    };

    // Read into the BFF's own model, so that nothing else the API says reaches the browser.
    private static BlockerList? Blockers(ApiError error)
    {
        var blockers = error.Extensions?.GetValueOrDefault(BlockersKey);
        if (blockers is JsonElement { ValueKind: JsonValueKind.Object } list)
        {
            return list.Deserialize<BlockerList>(JsonSerializerOptions.Web);
        }

        return null;
    }

    // The API sends `errors` per field for a rejected request, and as a list for other failures.
    private static Dictionary<string, string[]>? FieldErrors(ApiError error)
    {
        var errors = error.Extensions?.GetValueOrDefault(ErrorsKey);
        if (errors is JsonElement { ValueKind: JsonValueKind.Object } fields)
        {
            return fields.Deserialize<Dictionary<string, string[]>>();
        }

        return null;
    }
}
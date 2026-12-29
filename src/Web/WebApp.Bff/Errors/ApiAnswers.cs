using Dilcore.WebApi.Client.Errors;
using FluentResults;

namespace Dilcore.WebApp.Bff.Errors;

/// <summary>Turns an answer of the client into the BFF's own model, and logs what failed.</summary>
internal sealed class ApiAnswers(ILogger<ApiAnswers> logger)
{
    public Result<TModel> Read<TApi, TModel>(Result<TApi> answer, Func<TApi, TModel> toModel)
    {
        if (answer.IsFailed)
        {
            return Result.Fail<TModel>(Translate(answer.Errors.OfType<ApiError>().First()));
        }

        // The API may answer with success and nothing in it.
        if (answer.Value is { } value)
        {
            return Result.Ok(toModel(value));
        }

        return Result.Fail<TModel>(BffErrors.UnreadableAnswer());
    }

    /// <summary>For an operation that answers with success and nothing else.</summary>
    public Result<TModel> Read<TModel>(Result answer, TModel model)
    {
        if (answer.IsFailed)
        {
            return Result.Fail<TModel>(Translate(answer.Errors.OfType<ApiError>().First()));
        }

        return Result.Ok(model);
    }

    private BffError Translate(ApiError error)
    {
        var detail = LogRedaction.Redact(error.Message);
        logger.LogApiFailure(error.StatusCode, error.Code, error.TraceId, detail);

        return ApiErrorTranslation.Translate(error);
    }
}
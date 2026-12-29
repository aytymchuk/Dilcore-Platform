using FluentResults;

namespace Dilcore.WebApp.Bff.Errors;

internal static class EndpointResults
{
    public static IResult ToEndpointResult<T>(this Result<T> result, HttpContext context)
    {
        if (result.IsSuccess)
        {
            return TypedResults.Ok(result.Value);
        }

        return BffProblems.Create(context, result.Errors.OfType<BffError>().First());
    }
}
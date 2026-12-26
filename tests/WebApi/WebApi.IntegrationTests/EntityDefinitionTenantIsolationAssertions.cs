using Dilcore.WebApi.Client.Errors;
using FluentResults;
using Shouldly;

namespace Dilcore.WebApi.IntegrationTests;

internal static class EntityDefinitionTenantIsolationAssertions
{
    public static void AssertSameNotFound(ResultBase actual, ResultBase unknown)
    {
        actual.IsFailed.ShouldBeTrue();
        unknown.IsFailed.ShouldBeTrue();
        var actualError = GetApiError(actual);
        var unknownError = GetApiError(unknown);
        actualError.StatusCode.ShouldBe(404);
        actualError.StatusCode.ShouldBe(unknownError.StatusCode);
        actualError.Code.ShouldBe(unknownError.Code);
    }

    public static void AssertDoesNotDisclose(ResultBase result, string tenantName, string displayName)
    {
        var text = JoinErrorMessages(result);
        text.ShouldNotContain(tenantName);
        text.ShouldNotContain(displayName);
    }

    private static string JoinErrorMessages(ResultBase result)
    {
        var messages = new List<string>();
        foreach (var error in result.Errors)
        {
            messages.Add(error.Message);
        }

        return string.Join(" ", messages);
    }

    private static ApiError GetApiError(ResultBase result)
    {
        var apiError = result.Errors.OfType<ApiError>().FirstOrDefault();
        if (apiError is null)
        {
            throw new InvalidOperationException("Expected an ApiError for the not-found response.");
        }

        return apiError;
    }
}
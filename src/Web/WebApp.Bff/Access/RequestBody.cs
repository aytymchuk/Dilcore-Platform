using System.Text.Json;
using Dilcore.WebApp.Bff.Errors;
using FluentResults;

namespace Dilcore.WebApp.Bff.Access;

/// <summary>
/// Reads the body after the access checks. A bound parameter is read before them, so that a refused
/// request with a bad body would get 400.
/// </summary>
internal static class RequestBody
{
    public static async Task<Result<T>> ReadAsync<T>(HttpContext context)
        where T : class
    {
        var body = context.Request.HasJsonContentType() ? await ParseAsync<T>(context) : null;
        if (body is null)
        {
            return Result.Fail<T>(BffErrors.UnreadableRequest());
        }

        return Result.Ok(body);
    }

    private static async Task<T?> ParseAsync<T>(HttpContext context)
        where T : class
    {
        try
        {
            return await context.Request.ReadFromJsonAsync<T>(context.RequestAborted);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
using Dilcore.Results.Abstractions;
using FluentResults;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.WebApi;

/// <summary>Reads a request body as one JSON object.</summary>
internal static class RecordBody
{
    private const string Refusal = "The body must be one JSON object.";

    private static readonly JsonLoadSettings LoadSettings =
        new() { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error };

    public static async Task<Result<JObject>> ReadAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        using var text = new StreamReader(request.Body);
        using var reader = CreateReader(text);
        try
        {
            return await LoadAsync(reader, cancellationToken);
        }
        catch (JsonException)
        {
            return Refuse();
        }
    }

    // Text that looks like a date stays text, and numbers stay exact.
    private static JsonTextReader CreateReader(TextReader text) =>
        new(text) { DateParseHandling = DateParseHandling.None, FloatParseHandling = FloatParseHandling.Decimal };

    private static async Task<Result<JObject>> LoadAsync(JsonTextReader reader, CancellationToken cancellationToken)
    {
        var record = await JObject.LoadAsync(reader, LoadSettings, cancellationToken);
        var hasMore = await reader.ReadAsync(cancellationToken);

        return hasMore ? Refuse() : Result.Ok(record);
    }

    private static Result<JObject> Refuse() =>
        Result.Fail<JObject>(new ValidationError(Refusal, ProblemDetailsConstants.DataValidationFailed));
}
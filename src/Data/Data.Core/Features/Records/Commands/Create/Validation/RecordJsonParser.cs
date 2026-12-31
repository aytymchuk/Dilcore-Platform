using Dilcore.Results.Abstractions;
using FluentResults;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Dilcore.Data.Core.Features.Records.Commands.Create.Validation;

internal static class RecordJsonParser
{
    private static readonly JsonLoadSettings LoadSettings = new()
    {
        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
    };

    public static Result<JObject> Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Invalid("The request body must be a JSON object.");
        }

        try
        {
            return ReadObject(raw);
        }
        catch (JsonException ex)
        {
            return FromJsonException(ex);
        }
    }

    private static Result<JObject> ReadObject(string raw)
    {
        using var reader = RecordJson.CreateReader(raw);
        var startsObject = reader.Read() && reader.TokenType == JsonToken.StartObject;
        if (startsObject)
        {
            return ReadRoot(reader);
        }

        return Invalid("The request body must be a JSON object.");
    }

    private static Result<JObject> ReadRoot(JsonTextReader reader)
    {
        var root = JObject.Load(reader, LoadSettings);
        return reader.Read()
            ? Invalid("The request body has content after the JSON object.")
            : Result.Ok(root);
    }

    private static Result<JObject> FromJsonException(JsonException ex)
    {
        if (ex is JsonReaderException readerEx && IsInvalidNumericLiteral(readerEx))
        {
            return Result.Fail<JObject>(RecordErrors.At(readerEx.Path!, "The value must be a finite number."));
        }

        return Invalid($"The request body is not valid JSON: {ex.Message}");
    }

    private static bool IsInvalidNumericLiteral(JsonReaderException ex) =>
        !string.IsNullOrEmpty(ex.Path)
        && (ex.Message.Contains("not a valid decimal", StringComparison.OrdinalIgnoreCase)
            || ex.Message.Contains("Cannot read NaN", StringComparison.OrdinalIgnoreCase)
            || ex.Message.Contains("Cannot read Infinity", StringComparison.OrdinalIgnoreCase)
            || ex.Message.Contains("Cannot read -Infinity", StringComparison.OrdinalIgnoreCase));

    private static Result<JObject> Invalid(string message) =>
        Result.Fail<JObject>(new ValidationError(message, ProblemDetailsConstants.DataValidationFailed));
}
using Dilcore.Results.Abstractions;

namespace Dilcore.Data.Core.Features.Records.Shared;

internal static class RecordErrors
{
    public static ValidationError At(string path, string message) =>
        new(message, ProblemDetailsConstants.DataValidationFailed) { Path = path };

    public static NotFoundError NotFound(Guid id) => new($"Record '{id:D}' was not found.");

    public static ConflictError Outdated(Guid id) => new($"Record '{id:D}' was changed since it was read.");

    public static string Join(string prefix, string name) =>
        prefix.Length == 0 ? name : $"{prefix}.{name}";
}
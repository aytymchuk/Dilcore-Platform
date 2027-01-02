using Dilcore.Data.Actors.Abstractions;
using Dilcore.Results.Abstractions;

namespace Dilcore.Data.Core.Features.Records.Shared;

internal static class RecordErrors
{
    public static ValidationError At(string path, string message) =>
        new(message, ProblemDetailsConstants.DataValidationFailed) { Path = path };

    public static AppError Refused(LinkRefusal refusal)
    {
        if (refusal.IsTaken)
        {
            return new ConflictError("A selected record is already linked to another record.");
        }

        return At(refusal.Field, $"Record '{refusal.Id:D}' was not found.");
    }

    public static NotFoundError NotFound(Guid id) => new($"Record '{id:D}' was not found.");

    public static ConflictError Outdated(Guid id) => new($"Record '{id:D}' was changed since it was read.");

    public static string Join(string prefix, string name) =>
        prefix.Length == 0 ? name : $"{prefix}.{name}";
}
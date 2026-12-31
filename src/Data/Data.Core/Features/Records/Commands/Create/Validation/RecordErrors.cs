using Dilcore.Results.Abstractions;

namespace Dilcore.Data.Core.Features.Records.Commands.Create.Validation;

internal static class RecordErrors
{
    public static ValidationError At(string path, string message) =>
        new(message, ProblemDetailsConstants.DataValidationFailed) { Path = path };

    public static string Join(string prefix, string name) =>
        prefix.Length == 0 ? name : $"{prefix}.{name}";
}
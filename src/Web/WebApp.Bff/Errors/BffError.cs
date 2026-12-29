using Dilcore.Results.Abstractions;

namespace Dilcore.WebApp.Bff.Errors;

/// <summary>
/// A failure as the browser may hear of it. Its message holds only the status and the code, because
/// the request pipeline logs messages and a <see cref="Detail"/> may name a person.
/// </summary>
internal sealed class BffError(int statusCode, string code, string detail) : AppError($"{statusCode} {code}", code, ErrorType.Failure)
{
    public int StatusCode { get; } = statusCode;

    public string Detail { get; } = detail;

    public string? TraceId { get; set; }

    public IReadOnlyDictionary<string, string[]>? FieldErrors { get; set; }

    public BlockerList? Blockers { get; set; }
}
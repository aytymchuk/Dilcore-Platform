using FluentResults;

namespace Dilcore.Results.Abstractions;

/// <summary>
/// Base class for application errors.
/// </summary>
public abstract class AppError : Error
{
    public string Code { get; }
    public ErrorType Type { get; }

    /// <summary>Where the rejected value is in the request, such as <c>fields[2].fields[0]</c>.</summary>
    public string? Path { get; init; }

    protected AppError(string message, string code, ErrorType type)
        : base(message)
    {
        Code = code;
        Type = type;
    }
}
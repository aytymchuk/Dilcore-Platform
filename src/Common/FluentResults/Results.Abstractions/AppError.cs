using FluentResults;

namespace Dilcore.Results.Abstractions;

/// <summary>
/// Base class for application errors.
/// </summary>
public abstract class AppError : Error
{
    public string Code { get; }
    public ErrorType Type { get; }

    protected AppError(string message, string code, ErrorType type)
        : base(message)
    {
        Code = code;
        Type = type;
    }
}

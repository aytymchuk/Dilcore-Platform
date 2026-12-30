namespace Dilcore.Results.Abstractions;

public class ValidationError : AppError
{
    public ValidationError(string message, string code = ProblemDetailsConstants.ValidationError)
        : base(message, code, ErrorType.Validation)
    {
    }

    /// <summary>Where the rejected value is in the request, such as <c>fields[2].fields[0]</c>.</summary>
    public string? Path { get; init; }
}
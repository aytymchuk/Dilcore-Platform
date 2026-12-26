namespace Dilcore.Results.Abstractions;

public class ValidationError : AppError
{
    public ValidationError(string message, string code = ProblemDetailsConstants.ValidationError)
        : base(message, code, ErrorType.Validation)
    {
    }
}

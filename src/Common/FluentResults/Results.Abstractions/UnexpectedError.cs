namespace Dilcore.Results.Abstractions;

public class UnexpectedError : AppError
{
    public UnexpectedError(string message, string code = ProblemDetailsConstants.UnexpectedError)
        : base(message, code, ErrorType.Unexpected)
    {
    }
}

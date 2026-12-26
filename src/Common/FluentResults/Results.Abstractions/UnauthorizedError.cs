namespace Dilcore.Results.Abstractions;

public class UnauthorizedError : AppError
{
    public UnauthorizedError(string message, string code = ProblemDetailsConstants.Unauthorized)
        : base(message, code, ErrorType.Unauthorized)
    {
    }
}

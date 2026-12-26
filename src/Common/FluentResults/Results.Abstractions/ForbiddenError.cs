namespace Dilcore.Results.Abstractions;

public class ForbiddenError : AppError
{
    public ForbiddenError(string message, string code = ProblemDetailsConstants.Forbidden)
        : base(message, code, ErrorType.Forbidden)
    {
    }
}

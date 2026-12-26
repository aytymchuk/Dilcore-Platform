namespace Dilcore.Results.Abstractions;

public class NotFoundError : AppError
{
    public NotFoundError(string message, string code = ProblemDetailsConstants.NotFound)
        : base(message, code, ErrorType.NotFound)
    {
    }
}

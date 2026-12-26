namespace Dilcore.Results.Abstractions;

public class ConflictError : AppError
{
    public ConflictError(string message, string code = ProblemDetailsConstants.Conflict)
        : base(message, code, ErrorType.Conflict)
    {
    }
}

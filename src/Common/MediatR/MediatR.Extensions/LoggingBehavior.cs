using FluentResults;

namespace Dilcore.MediatR.Extensions;

public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

    public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;

        _logger.LogHandlingRequest(requestName);

        try
        {
            return await HandleRequestAsync(next, cancellationToken, requestName);
        }
        catch (Exception ex)
        {
            _logger.LogErrorHandlingRequest(ex, requestName);
            throw;
        }
    }

    private async Task<TResponse> HandleRequestAsync(
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken,
        string requestName)
    {
        var response = await next(cancellationToken);
        LogResponse(response, requestName);
        return response;
    }

    private void LogResponse(TResponse response, string requestName)
    {
        if (response is IResultBase result)
        {
            LogResult(result, requestName);
            return;
        }

        _logger.LogHandledRequest(requestName);
    }

    private void LogResult(IResultBase result, string requestName)
    {
        if (result.IsFailed)
        {
            LogFailedResult(result, requestName);
            return;
        }

        _logger.LogHandledRequest(requestName);
    }

    private void LogFailedResult(IResultBase result, string requestName)
    {
        var errorMessages = new List<string>();
        ProcessErrors(result.Errors, errorMessages, requestName);

        _logger.LogRequestFailed(requestName, string.Join(", ", errorMessages));
    }

    private void ProcessErrors(IEnumerable<IReason> reasons, List<string> messages, string requestName)
    {
        foreach (var reason in reasons)
        {
            ProcessReason(reason, messages, requestName);
        }
    }

    private void ProcessReason(IReason reason, List<string> messages, string requestName)
    {
        if (reason is not IError error)
        {
            return;
        }

        messages.Add(error.Message);
        LogExceptionalError(error, requestName);
        ProcessErrors(error.Reasons, messages, requestName);
    }

    private void LogExceptionalError(IError error, string requestName)
    {
        if (error is not ExceptionalError exceptionalError)
        {
            return;
        }

        _logger.LogRequestFailedWithException(exceptionalError.Exception, requestName, error.Message);
    }
}

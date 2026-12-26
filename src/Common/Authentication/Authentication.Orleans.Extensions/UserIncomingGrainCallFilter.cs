namespace Dilcore.Authentication.Orleans.Extensions;

/// <summary>
/// Incoming grain call filter that extracts user context from Orleans RequestContext
/// and makes it available within the grain method execution.
/// </summary>
public sealed class UserIncomingGrainCallFilter : IIncomingGrainCallFilter
{
    private readonly ILogger<UserIncomingGrainCallFilter> _logger;

    public UserIncomingGrainCallFilter(ILogger<UserIncomingGrainCallFilter> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Intercepts incoming grain calls to extract and validate user context.
    /// </summary>
    public async Task Invoke(IIncomingGrainCallContext context)
    {
        LogUserContext(context);

        // Continue with the grain call
        await context.Invoke();
    }

    private void LogUserContext(IIncomingGrainCallContext context)
    {
        var userContext = OrleansUserContextAccessor.GetUserContext();
        if (userContext is not null)
        {
            LogExtractedUserContext(context, userContext);
            return;
        }

        LogMissingUserContext(context);
    }

    private void LogExtractedUserContext(IIncomingGrainCallContext context, IUserContext userContext)
    {
        _logger.LogUserContextExtracted(
            context.Grain?.GetType().Name ?? "Unknown",
            context.InterfaceMethod?.Name ?? "Unknown",
            userContext.Id,
            userContext.Email);
    }

    private void LogMissingUserContext(IIncomingGrainCallContext context)
    {
        _logger.LogUserContextNotFound(
            context.Grain?.GetType().Name ?? "Unknown",
            context.InterfaceMethod?.Name ?? "Unknown");
    }
}

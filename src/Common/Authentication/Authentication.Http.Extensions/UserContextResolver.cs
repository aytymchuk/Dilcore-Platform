using Dilcore.Authentication.Abstractions.Exceptions;

namespace Dilcore.Authentication.Http.Extensions;

/// <summary>
/// Resolves user context lazily using registered providers.
/// Registered as a singleton for use in telemetry enrichment (OpenTelemetry) where
/// per-request scoped services are not available. The resolver safely accesses per-request
/// data by delegating to IUserContextProvider implementations, which use IHttpContextAccessor
/// to retrieve the current request's HttpContext. This design allows the singleton resolver
/// to be injected into singleton telemetry processors while still resolving user data
/// correctly for each request.
/// </summary>
public sealed class UserContextResolver : IUserContextResolver
{
    private readonly IEnumerable<IUserContextProvider> _providers;
    private readonly ILogger<UserContextResolver> _logger;

    public UserContextResolver(
        IEnumerable<IUserContextProvider> providers,
        ILogger<UserContextResolver> logger)
    {
        _providers = providers.OrderByDescending(GetProviderPriority);
        _logger = logger;
    }

    public IUserContext Resolve()
    {
        if (TryResolve(out var userContext))
        {
            return userContext!;
        }

        _logger.LogNoUserResolved();
        throw new UserNotResolvedException("No user could be resolved from the current request.");
    }

    public bool TryResolve(out IUserContext? userContext)
    {
        userContext = _providers
            .Select(TryResolveFromProvider)
            .FirstOrDefault(context => context is not null);
        return userContext is not null;
    }

    private static int GetProviderPriority(IUserContextProvider provider) => provider.Priority;

    private IUserContext? TryResolveFromProvider(IUserContextProvider provider)
    {
        var userContext = provider.GetUserContext();
        if (userContext is null)
        {
            return null;
        }

        _logger.LogUserResolved(provider.GetType().Name, userContext.Id);
        return userContext;
    }
}

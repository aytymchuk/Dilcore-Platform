using System.Security.Claims;
using Dilcore.Authentication.Abstractions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;

namespace Dilcore.Authentication.Auth0;

/// <summary>
/// Transforms claims by enriching them with user data from Auth0 if missing.
/// Implements caching to minimize Auth0 API calls.
/// </summary>
public sealed class Auth0ClaimsTransformation : IClaimsTransformation
{
    private readonly IAuth0UserService _auth0UserService;
    private readonly HybridCache _cache;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<Auth0ClaimsTransformation> _logger;
    private readonly TimeSpan _cacheExpiration;

    private const string BearerScheme = "Bearer";

    public Auth0ClaimsTransformation(
        IAuth0UserService auth0UserService,
        HybridCache cache,
        IHttpContextAccessor httpContextAccessor,
        ILogger<Auth0ClaimsTransformation> logger,
        Auth0Settings settings)
    {
        _auth0UserService = auth0UserService;
        _cache = cache;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
        _cacheExpiration = TimeSpan.FromMinutes(settings.UserProfileCacheMinutes);
    }

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true)
        {
            return principal;
        }

        var userId = ResolveUserId(principal);
        if (userId == null)
        {
            return principal;
        }

        return await EnrichPrincipalAsync(principal, userId);
    }

    private static string? ResolveUserId(ClaimsPrincipal principal)
    {
        return principal.FindFirst(UserConstants.SubjectClaimType)?.Value
               ?? principal.FindFirst(UserConstants.UserIdClaimType)?.Value
               ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }

    private async Task<ClaimsPrincipal> EnrichPrincipalAsync(ClaimsPrincipal principal, string userId)
    {
        var hasEmail = HasEmailClaim(principal);
        var hasName = HasNameClaim(principal);
        if (hasEmail && hasName)
        {
            return principal;
        }

        return await EnrichFromHttpContextAsync(principal, userId, hasEmail, hasName);
    }

    private static bool HasEmailClaim(ClaimsPrincipal principal)
    {
        return principal.FindFirst(UserConstants.EmailClaimType) != null
               || principal.FindFirst(ClaimTypes.Email) != null;
    }

    private static bool HasNameClaim(ClaimsPrincipal principal)
    {
        return principal.FindFirst(UserConstants.NameClaimType) != null
               || principal.FindFirst(ClaimTypes.Name) != null;
    }

    private async Task<ClaimsPrincipal> EnrichFromHttpContextAsync(
        ClaimsPrincipal principal,
        string userId,
        bool hasEmail,
        bool hasName)
    {
        // Get access token from Authorization header (avoiding GetTokenAsync to prevent infinite recursion)
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null)
        {
            return principal;
        }

        return await EnrichWithAccessTokenAsync(principal, userId, hasEmail, hasName, httpContext);
    }

    private async Task<ClaimsPrincipal> EnrichWithAccessTokenAsync(
        ClaimsPrincipal principal,
        string userId,
        bool hasEmail,
        bool hasName,
        HttpContext httpContext)
    {
        var accessToken = GetAccessTokenFromHeader(httpContext);
        if (string.IsNullOrEmpty(accessToken))
        {
            _logger.LogNoAccessToken();
            return principal;
        }

        return await ApplyCachedProfileAsync(principal, userId, hasEmail, hasName, httpContext, accessToken);
    }

    private async Task<ClaimsPrincipal> ApplyCachedProfileAsync(
        ClaimsPrincipal principal,
        string userId,
        bool hasEmail,
        bool hasName,
        HttpContext httpContext,
        string accessToken)
    {
        var profile = await GetCachedProfileAsync(userId, accessToken, httpContext.RequestAborted);
        if (profile == null)
        {
            return principal;
        }

        _logger.LogAuth0ProfileCacheHit(userId);
        return AddMissingClaims(principal, profile, hasEmail, hasName, GetIssuer(httpContext));
    }

    private async Task<Auth0UserProfile?> GetCachedProfileAsync(
        string userId,
        string accessToken,
        CancellationToken cancellationToken)
    {
        // Get or create cached profile using HybridCache
        var cacheKey = $"auth0_user_{userId}";
        return await _cache.GetOrCreateAsync(
            cacheKey,
            LoadProfileAsync,
            CreateCacheEntryOptions(),
            tags: null,
            cancellationToken: cancellationToken);

        ValueTask<Auth0UserProfile?> LoadProfileAsync(CancellationToken cancel) =>
            new(FetchUserProfileAsync(userId, accessToken, cancel));
    }

    private async Task<Auth0UserProfile?> FetchUserProfileAsync(
        string userId,
        string accessToken,
        CancellationToken cancellationToken)
    {
        // Fetch from Auth0
        _logger.LogAuth0ProfileCacheMiss(userId);
        var userProfile = await _auth0UserService.GetUserProfileAsync(accessToken, cancellationToken);
        LogFetchedProfile(userId, userProfile);
        return userProfile;
    }

    private void LogFetchedProfile(string userId, Auth0UserProfile? userProfile)
    {
        if (userProfile == null)
        {
            return;
        }

        _logger.LogAuth0ProfileFetched(userId);
    }

    private HybridCacheEntryOptions CreateCacheEntryOptions()
    {
        return new HybridCacheEntryOptions
        {
            Expiration = _cacheExpiration,
            LocalCacheExpiration = _cacheExpiration
        };
    }

    private static string GetIssuer(HttpContext httpContext)
    {
        return $"{httpContext.Request.Scheme}://{httpContext.Request.Host}";
    }

    private static string? GetAccessTokenFromHeader(HttpContext httpContext)
    {
        // Robustly parse Authorization header
        var authHeader = FindBearerAuthorizationHeader(httpContext);
        if (string.IsNullOrWhiteSpace(authHeader))
        {
            return null;
        }

        return ParseBearerToken(authHeader);
    }

    private static string? FindBearerAuthorizationHeader(HttpContext httpContext)
    {
        return httpContext.Request.Headers.Authorization.FirstOrDefault(IsBearerHeader);
    }

    private static bool IsBearerHeader(string? header)
    {
        return header?.StartsWith(BearerScheme, StringComparison.OrdinalIgnoreCase) ?? false;
    }

    private static string? ParseBearerToken(string authHeader)
    {
        var parts = authHeader.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (!HasBearerToken(parts))
        {
            return null;
        }

        return parts[1].Trim();
    }

    private static bool HasBearerToken(string[] parts)
    {
        var hasTokenPart = parts.Length > 1;
        var isBearerScheme = hasTokenPart && parts[0].Equals(BearerScheme, StringComparison.OrdinalIgnoreCase);
        return isBearerScheme && !string.IsNullOrWhiteSpace(parts[1]);
    }

    private ClaimsPrincipal AddMissingClaims(
        ClaimsPrincipal principal,
        Auth0UserProfile profile,
        bool hasEmail,
        bool hasName,
        string issuer)
    {
        var clonedPrincipal = principal.Clone();
        var identity = (ClaimsIdentity)clonedPrincipal.Identity!;
        var claimsAdded = new List<string>();

        TryAddEmailClaim(identity, profile, hasEmail, issuer, claimsAdded);
        TryAddNameClaim(identity, profile, hasName, issuer, claimsAdded);
        LogAddedClaims(claimsAdded);

        return clonedPrincipal;
    }

    private static void TryAddEmailClaim(
        ClaimsIdentity identity,
        Auth0UserProfile profile,
        bool hasEmail,
        string issuer,
        List<string> claimsAdded)
    {
        if (hasEmail || string.IsNullOrEmpty(profile.Email))
        {
            return;
        }

        identity.AddClaim(new Claim(ClaimTypes.Email, profile.Email, ClaimValueTypes.String, issuer));
        claimsAdded.Add("email");
    }

    private static void TryAddNameClaim(
        ClaimsIdentity identity,
        Auth0UserProfile profile,
        bool hasName,
        string issuer,
        List<string> claimsAdded)
    {
        if (hasName || string.IsNullOrEmpty(profile.Name))
        {
            return;
        }

        identity.AddClaim(new Claim(ClaimTypes.Name, profile.Name, ClaimValueTypes.String, issuer));
        claimsAdded.Add("name");
    }

    private void LogAddedClaims(List<string> claimsAdded)
    {
        if (claimsAdded.Count == 0)
        {
            return;
        }

        _logger.LogClaimsAdded(string.Join(", ", claimsAdded));
    }
}

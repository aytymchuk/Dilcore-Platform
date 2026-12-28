namespace Dilcore.WebApp.Bff.Proxy;

/// <summary>An API the BFF calls for the React app.</summary>
/// <param name="ClientName">Its client of the HTTP client factory.</param>
/// <param name="BaseUrl">Its address. Without one, its routes answer 503.</param>
/// <param name="PathPrefix">The part of the app's path that the API does not have.</param>
/// <param name="Routes">What the app may call. Everything else under /api stays unknown.</param>
internal sealed record BackendApi(string ClientName, Uri? BaseUrl, string PathPrefix, IReadOnlyList<string> Routes);